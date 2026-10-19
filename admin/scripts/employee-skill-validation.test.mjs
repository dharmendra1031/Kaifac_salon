import assert from 'node:assert/strict';
import test from 'node:test';
import { findUnavailableEmployeeSkills } from '../src/features/employees/employeeSkillValidation.ts';

const options = {
  branches: [
    { id: 2, name: 'Branch Two' },
    { id: 3, name: 'Branch Three' },
  ],
  services: [
    { id: 27, nameEnglish: 'Hair cut', branchIds: [2] },
    { id: 68, nameEnglish: 'Hair cut 3', branchIds: [3] },
  ],
};
const skills = { 27: { proficiencyLevel: 3 }, 68: { proficiencyLevel: 3 } };

test('shows legacy skills from another branch while accepting a new matching service', () => {
  const draft = { branchIds: [3], skills };
  assert.deepEqual(findUnavailableEmployeeSkills(draft, options), [{
    serviceId: 27,
    serviceName: 'Hair cut',
    availableBranchNames: ['Branch Two'],
  }]);
  assert.ok(draft.skills[27], 'the hidden legacy skill is not silently removed');
});

test('a second assigned branch can resolve a skill mismatch without deletion', () => {
  assert.deepEqual(findUnavailableEmployeeSkills({ branchIds: [2, 3], skills }, options), []);
});

test('unavailable saved services still show their name for explicit removal', () => {
  const draft = { branchIds: [3], skills: { 27: skills[27], 99: skills[27] } };
  assert.deepEqual(findUnavailableEmployeeSkills(draft, options, [
    { serviceId: 99, serviceNameEnglish: 'Legacy service' },
  ]).map((skill) => [skill.serviceId, skill.serviceName]), [
    [27, 'Hair cut'], [99, 'Legacy service'],
  ]);
});

test('a valid new service alone is never rejected', () => {
  assert.deepEqual(findUnavailableEmployeeSkills({ branchIds: [3], skills: { 68: skills[68] } }, options), []);
});
