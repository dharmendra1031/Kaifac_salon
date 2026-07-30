import fs from "node:fs";
import path from "node:path";

const root = path.resolve(import.meta.dirname, "..");
const httpDir = path.join(root, "backend", "http");
const outputDir = path.join(root, "postman");

const defaultVariables = new Map([
  ["baseUrl", "http://localhost:5001"],
  ["ownerLogin", "admin@keifac.com"],
  ["ownerPassword", ""],
  ["accessToken", ""],
  ["branchId", ""],
]);

function parseHttpFile(filePath) {
  const text = fs.readFileSync(filePath, "utf8").replace(/\r\n/g, "\n");
  for (const match of text.matchAll(/^@([A-Za-z0-9_]+)\s*=\s*(.*)$/gm)) {
    const [, key, value] = match;
    if (!defaultVariables.has(key)) defaultVariables.set(key, value.trim());
  }

  return text.split(/^###\s*/gm).slice(1).flatMap((section, index) => {
    const lines = section.split("\n");
    const name = (lines.shift() || `Request ${index + 1}`).trim();
    let requestLineIndex = lines.findIndex(line => /^(GET|POST|PUT|PATCH|DELETE)\s+\S+/i.test(line.trim()));
    if (requestLineIndex < 0) return [];

    const comments = lines.slice(0, requestLineIndex)
      .filter(line => line.trim().startsWith("#"))
      .map(line => line.trim().replace(/^#\s?/, ""));
    const [method, rawUrl] = lines[requestLineIndex].trim().split(/\s+/, 2);
    let cursor = requestLineIndex + 1;
    const headers = [];
    while (cursor < lines.length && lines[cursor].trim() !== "") {
      const line = lines[cursor].trim();
      const separator = line.indexOf(":");
      if (separator > 0 && !line.startsWith("#")) {
        headers.push({ key: line.slice(0, separator).trim(), value: line.slice(separator + 1).trim(), type: "text" });
      }
      cursor++;
    }
    while (cursor < lines.length && lines[cursor].trim() === "") cursor++;
    const body = lines.slice(cursor).join("\n").trim();

    const tests = [
      "pm.test(\"Response is not a server error\", function () { pm.expect(pm.response.code).to.be.below(500); });",
      "pm.test(\"Authenticated request is not rejected as anonymous\", function () { pm.expect(pm.response.code).to.not.eql(401); });",
      "if (pm.response.code >= 400) { pm.test(\"Error response is structured JSON\", function () { const contentType = pm.response.headers.get(\"Content-Type\") || \"\"; pm.expect(contentType.toLowerCase()).to.include(\"json\"); const problem = pm.response.json(); pm.expect(problem).to.be.an(\"object\"); pm.expect(problem.status || pm.response.code).to.eql(pm.response.code); }); }",
      "pm.test(\"Response time is below 5 seconds\", function () { pm.expect(pm.response.responseTime).to.be.below(5000); });",
      "if (pm.response.text()) { pm.test(\"JSON response is parseable when declared as JSON\", function () { const contentType = pm.response.headers.get(\"Content-Type\") || \"\"; if (contentType.includes(\"json\")) pm.response.json(); }); }",
    ];

    if (/\/api\/auth\/login$/i.test(rawUrl)) {
      tests.push(
        "if (pm.response.code === 200) { const data = pm.response.json(); const token = data.accessToken || data.token; if (token) pm.environment.set(\"accessToken\", token); const session = data.user || data.session || data; const branch = session.currentBranchId || session.defaultBranchId; if (branch) pm.environment.set(\"branchId\", branch); }",
        "if (pm.response.code === 200 && pm.environment.get(\"accessToken\")) pm.environment.set(\"token\", pm.environment.get(\"accessToken\"));",
        "pm.test(\"Successful login returns an access token\", function () { if (pm.response.code === 200) pm.expect(pm.environment.get(\"accessToken\")).to.not.be.empty; });",
      );
    }

    const request = {
      method: method.toUpperCase(),
      header: headers,
      url: rawUrl,
      description: comments.join("\n"),
    };
    if (body) request.body = { mode: "raw", raw: body, options: { raw: { language: "json" } } };

    return [{
      name,
      request,
      event: [{ listen: "test", script: { type: "text/javascript", exec: tests } }],
    }];
  });
}

const folders = fs.readdirSync(httpDir)
  .filter(name => name.endsWith(".http"))
  .sort()
  .map(file => ({
    name: file.replace(/\.http$/, "").replaceAll("-", " "),
    description: `Generated from backend/http/${file}`,
    item: parseHttpFile(path.join(httpDir, file)),
  }))
  .sort((left, right) => {
    const priority = name => name === "authentication" ? 0 : name === "initial setup" ? 1 : 2;
    return priority(left.name) - priority(right.name) || left.name.localeCompare(right.name);
  });

// Authentication must run before protected business folders so a collection
// run validates authorized behavior instead of accepting a wave of 401s.
folders.sort((left, right) => {
  if (left.name === "authentication") return -1;
  if (right.name === "authentication") return 1;
  return left.name.localeCompare(right.name);
});

function normalizeRoute(value) {
  const normalized = value.replace(/^\{\{baseUrl\}\}/, "").split("?")[0].replace(/\{\{[^}]+\}\}/g, "{id}").replace(/:[a-z]+(?=})/gi, "");
  return normalized.length > 1 ? normalized.replace(/\/$/, "") : normalized;
}

function discoverMappedEndpoints() {
  const endpointRoot = path.join(root, "backend", "src", "KaifacSalon.Api", "Endpoints");
  const files = [];
  const visit = directory => {
    for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
      const fullPath = path.join(directory, entry.name);
      if (entry.isDirectory()) visit(fullPath);
      else if (entry.name.endsWith("Endpoints.cs")) files.push(fullPath);
    }
  };
  visit(endpointRoot);

  const discovered = [];
  for (const file of files) {
    const source = fs.readFileSync(file, "utf8");
    const groups = new Map([["endpoints", ""], ["e", ""]]);
    for (const match of source.matchAll(/(?:var\s+)?(\w+)\s*=\s*(?:endpoints|e)\s*\.MapGroup\(\s*"([^"]+)"\s*\)/gs)) {
      groups.set(match[1], match[2]);
    }
    for (const match of source.matchAll(/\b(\w+)\s*\.Map(Get|Post|Put|Patch|Delete)\(\s*"([^"]+)"/gs)) {
      const [, target, method, route] = match;
      if (!groups.has(target)) continue;
      discovered.push({
        module: path.basename(file, ".cs"),
        method: method.toUpperCase(),
        route: `${groups.get(target)}${route}`.replace(/\/+/g, "/"),
      });
    }
  }
  return discovered;
}

const documentedKeys = new Set(folders.flatMap(folder => folder.item.map(item => `${item.request.method} ${normalizeRoute(item.request.url)}`)));
const missingEndpoints = discoverMappedEndpoints().filter(endpoint => {
  const normalized = normalizeRoute(endpoint.route);
  const key = `${endpoint.method} ${normalized.replace(/\{[^}]+\}/g, "{id}")}`;
  return ![...documentedKeys].some(documented => documented.replace(/\{[^}]+\}/g, "{id}") === key);
});

if (missingEndpoints.length) {
  folders.push({
    name: "source endpoint inventory",
    description: "Routes discovered from endpoint mappings that do not yet have a rich backend/http example. These requests provide contract/authorization coverage; add valid IDs and bodies before expecting a business-success response.",
    item: missingEndpoints.map(endpoint => {
      for (const match of endpoint.route.matchAll(/\{([^}:]+)(?::[^}]+)?\}/g)) {
        const parameter = match[1];
        if (!defaultVariables.has(parameter)) {
          defaultVariables.set(parameter, parameter.toLowerCase().includes("reportkey") ? "sales-summary" : "00000000-0000-0000-0000-000000000000");
        }
      }
      const url = `{{baseUrl}}${endpoint.route.replace(/\{[^}:]+(?::[^}]+)?\}/g, match => `{{${match.slice(1, -1).split(":")[0]}}}`)}`;
      const request = { method: endpoint.method, header: [], url, description: `Source: ${endpoint.module}. Provide valid path variables and request body when required.` };
      if (["POST", "PUT", "PATCH"].includes(endpoint.method)) {
        request.header.push({ key: "Content-Type", value: "application/json", type: "text" });
        request.body = { mode: "raw", raw: "{}", options: { raw: { language: "json" } } };
      }
      return {
        name: `${endpoint.method} ${endpoint.route}`,
        request,
        event: [{ listen: "test", script: { type: "text/javascript", exec: [
          "pm.test(\"Endpoint does not crash\", () => pm.expect(pm.response.code).to.be.below(500));",
          "pm.test(\"Endpoint is reached with authentication\", () => pm.expect(pm.response.code).to.not.eql(401));",
          "pm.test(\"Endpoint returns a documented contract status\", () => pm.expect([200, 201, 204, 400, 403, 404, 409, 415]).to.include(pm.response.code));",
          "if (pm.response.code >= 400 && pm.response.code !== 415) { pm.test(\"Error response is structured JSON\", function () { const contentType = pm.response.headers.get(\"Content-Type\") || \"\"; pm.expect(contentType.toLowerCase()).to.include(\"json\"); const problem = pm.response.json(); pm.expect(problem).to.be.an(\"object\"); pm.expect(problem.status || pm.response.code).to.eql(pm.response.code); }); }",
          "pm.test(\"Response time is below 5 seconds\", () => pm.expect(pm.response.responseTime).to.be.below(5000));",
        ] } }],
      };
    }),
  });
}

// Human-readable replacement markers are useful in .http files but do not
// exercise GUID-constrained endpoint handlers. A valid empty GUID does.
for (const [key, value] of defaultVariables) {
  if (/id$/i.test(key) && key !== "branchId" && /replace|paste|after-create|accessible/i.test(value)) {
    defaultVariables.set(key, "00000000-0000-0000-0000-000000000000");
  }
}

// Never carry credentials or credential-like placeholders from source .http
// files into generated artifacts. Users enter these values only in their local
// Postman environment, and collection runs populate token aliases after login.
const sensitiveVariableNames = new Set(["ownerPassword", "accessToken", "token", "setupKey"]);
for (const key of sensitiveVariableNames) {
  if (defaultVariables.has(key)) defaultVariables.set(key, "");
}

const negativeTests = {
  name: "00 - Contract and security tests",
  item: [
    {
      name: "Health live returns 200",
      request: { method: "GET", header: [], url: "{{baseUrl}}/health/live" },
      event: [{ listen: "test", script: { type: "text/javascript", exec: [
        "pm.test(\"HTTP 200\", () => pm.response.to.have.status(200));",
        "pm.test(\"Healthy status\", () => pm.expect(pm.response.json().status).to.eql(\"healthy\"));",
      ] } }],
    },
    {
      name: "Health ready verifies database",
      request: { method: "GET", header: [], url: "{{baseUrl}}/health/ready" },
      event: [{ listen: "test", script: { type: "text/javascript", exec: [
        "pm.test(\"HTTP 200\", () => pm.response.to.have.status(200));",
        "pm.test(\"SQL Server connected\", () => pm.expect(pm.response.json().database).to.eql(\"sqlserver-connected\"));",
      ] } }],
    },
    {
      name: "Protected endpoint rejects missing token",
      request: { method: "GET", header: [], url: "{{baseUrl}}/api/auth/me", auth: { type: "noauth" } },
      event: [{ listen: "test", script: { type: "text/javascript", exec: ["pm.test(\"HTTP 401\", () => pm.response.to.have.status(401));"] } }],
    },
    {
      name: "Login rejects invalid credentials",
      request: {
        method: "POST",
        header: [{ key: "Content-Type", value: "application/json", type: "text" }],
        url: "{{baseUrl}}/api/auth/login",
        body: { mode: "raw", raw: JSON.stringify({ login: "invalid@example.com", password: "Invalid@Password1" }, null, 2), options: { raw: { language: "json" } } },
      },
      event: [{ listen: "test", script: { type: "text/javascript", exec: ["pm.test(\"HTTP 401\", () => pm.response.to.have.status(401));"] } }],
    },
  ],
};

const collection = {
  info: {
    name: "Kaifac Salon API - Complete Test Collection",
    description: "Executable API examples generated from the repository HTTP contracts. Set ownerPassword, run the Authentication login request, then run folders in order. Mutation requests create or update test data; use a disposable test database for a full collection run.",
    schema: "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
  },
  auth: { type: "bearer", bearer: [{ key: "token", value: "{{accessToken}}", type: "string" }] },
  variable: [...defaultVariables].map(([key, value]) => ({ key, value, type: "string" })),
  item: [negativeTests, ...folders],
};

const environment = {
  id: "4a795d89-64be-4fbf-9884-kaifaclocal",
  name: "Kaifac Salon - Local",
  values: [...defaultVariables].map(([key, value]) => ({
    key,
    value,
    enabled: true,
    type: sensitiveVariableNames.has(key) ? "secret" : "default",
  })),
  _postman_variable_scope: "environment",
  _postman_exported_using: "Kaifac Salon repository generator",
};

fs.mkdirSync(outputDir, { recursive: true });
fs.writeFileSync(path.join(outputDir, "KaifacSalon.postman_collection.json"), `${JSON.stringify(collection, null, 2)}\n`);
fs.writeFileSync(path.join(outputDir, "KaifacSalon.local.postman_environment.json"), `${JSON.stringify(environment, null, 2)}\n`);

const requestCount = folders.reduce((sum, folder) => sum + folder.item.length, 0) + negativeTests.item.length;
console.log(`Generated ${requestCount} Postman requests in ${folders.length + 1} folders (${missingEndpoints.length} source-inventory requests).`);
