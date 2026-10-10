"""Build the editable DayClosing.rdlc layout used by the API PDF renderer."""

from pathlib import Path
import xml.etree.ElementTree as ET

NS = "http://schemas.microsoft.com/sqlserver/reporting/2016/01/reportdefinition"
RD = "http://schemas.microsoft.com/SQLServer/reporting/reportdesigner"
ET.register_namespace("", NS)
ET.register_namespace("rd", RD)


def add(parent, name, value=None, **attributes):
    node = ET.SubElement(parent, f"{{{NS}}}{name}", attributes)
    if value is not None:
        node.text = value
    return node


def textbox(parent, name, value, top=None, left=None, width=None, height=None,
            align="Left", size="8pt", weight=None, background=None):
    box = add(parent, "Textbox", Name=name)
    add(box, "CanGrow", "true")
    add(box, "KeepTogether", "true")
    run = add(add(add(add(box, "Paragraphs"), "Paragraph"), "TextRuns"), "TextRun")
    add(run, "Value", value)
    style = add(run, "Style")
    add(style, "FontSize", size)
    if weight:
        add(style, "FontWeight", weight)
    add(style, "Color", "#172b3a")
    paragraph = box.find(f".//{{{NS}}}Paragraph")
    add(add(paragraph, "Style"), "TextAlign", align)
    for key, item in (("Top", top), ("Left", left), ("Height", height), ("Width", width)):
        if item:
            add(box, key, item)
    outer_style = add(box, "Style")
    if background:
        add(outer_style, "BackgroundColor", background)
    add(outer_style, "VerticalAlign", "Middle")
    for side in ("Left", "Right", "Top", "Bottom"):
        add(outer_style, f"Padding{side}", "3pt")
    return box


root = ET.Element(f"{{{NS}}}Report")
add(root, "AutoRefresh", "0")
source = add(add(root, "DataSources"), "DataSource", Name="LocalData")
connection = add(source, "ConnectionProperties")
add(connection, "DataProvider", "System.Data.DataSet")
add(connection, "ConnectString", "")
dataset = add(add(root, "DataSets"), "DataSet", Name="DayClosingRows")
query = add(dataset, "Query")
add(query, "DataSourceName", "LocalData")
add(query, "CommandText", "/* Local Query */")
fields = add(dataset, "Fields")
for field_name in ("RowKind", "C1", "C2", "C3", "C4", "C5", "C6", "C7"):
    field = add(fields, "Field", Name=field_name)
    add(field, "DataField", field_name)
    ET.SubElement(field, f"{{{RD}}}TypeName").text = "System.String"
branding = add(root.find(f"{{{NS}}}DataSets"), "DataSet", Name="ReportBranding")
branding_query = add(branding, "Query")
add(branding_query, "DataSourceName", "LocalData")
add(branding_query, "CommandText", "/* Local Query */")
branding_fields = add(branding, "Fields")
for field_name, type_name in (("SalonName", "String"), ("Logo", "Byte[]"),
                              ("LogoMimeType", "String"), ("HasLogo", "Boolean")):
    field = add(branding_fields, "Field", Name=field_name)
    add(field, "DataField", field_name)
    ET.SubElement(field, f"{{{RD}}}TypeName").text = f"System.{type_name}"

section = add(add(root, "ReportSections"), "ReportSection")
body = add(section, "Body")
items = add(body, "ReportItems")
logo = add(items, "Image", Name="SalonLogo")
add(logo, "Source", "Database")
add(logo, "Value", '=First(Fields!Logo.Value, "ReportBranding")')
add(logo, "MIMEType", '=First(Fields!LogoMimeType.Value, "ReportBranding")')
add(logo, "Sizing", "FitProportional")
add(add(logo, "Visibility"), "Hidden", '=Not First(Fields!HasLogo.Value, "ReportBranding")')
for name, value in (("Top", "0cm"), ("Left", "0cm"), ("Height", "0.55cm"),
                    ("Width", "1.4cm")):
    add(logo, name, value)
add(logo, "Style")
textbox(items, "SalonName", '=First(Fields!SalonName.Value, "ReportBranding")',
        "0cm", "1.6cm", "23.8cm", "0.55cm", "Center", "11pt", "Bold")
textbox(items, "Title", "SALON DAY CLOSING REPORT", "0.6cm", "0cm", "27cm", "0.55cm",
        "Center", "16pt", "Bold")
textbox(items, "Subtitle", "Daily Sales, Collection & Cash Reconciliation",
        "1.17cm", "0cm", "27cm", "0.48cm", "Center", "10pt")
textbox(items, "Date", '= "Date: " & Parameters!DateText.Value',
        "1.7cm", "0cm", "13.5cm", "0.48cm", weight="Bold")
textbox(items, "Branch", '= "Branch: " & Parameters!BranchText.Value',
        "1.7cm", "13.5cm", "13.5cm", "0.48cm", weight="Bold")
textbox(items, "Cashier", '= "Cashier: " & Parameters!CashierText.Value',
        "2.2cm", "0cm", "13.5cm", "0.48cm", weight="Bold")
textbox(items, "Opening", '= "Opening Cash: " & Parameters!OpeningCashText.Value',
        "2.2cm", "13.5cm", "13.5cm", "0.48cm", weight="Bold")

table = add(items, "Tablix", Name="DayClosingTable")
table_body = add(table, "TablixBody")
columns = add(table_body, "TablixColumns")
widths = ("4.0cm", "4.5cm", "3.2cm", "2.4cm", "4.3cm", "4.0cm", "4.6cm")
for width in widths:
    add(add(columns, "TablixColumn"), "Width", width)
row = add(add(table_body, "TablixRows"), "TablixRow")
add(row, "Height", "0.48cm")
cells = add(row, "TablixCells")
for index in range(1, 8):
    contents = add(add(cells, "TablixCell"), "CellContents")
    cell = textbox(contents, f"Value{index}", f"=Fields!C{index}.Value",
                   align="Left" if index < 3 else "Right")
    style = cell.find(f"{{{NS}}}Style")
    add(style, "BackgroundColor",
        '=IIF(Fields!RowKind.Value = "Section", "#dce9f2", '
        'IIF(Fields!RowKind.Value = "Header", "#f3f7fa", "White"))')
    border = add(style, "Border")
    add(border, "Color", "#dce5eb")
    add(border, "Style", "Solid")
    add(border, "Width", "0.35pt")
    run_style = cell.find(f".//{{{NS}}}TextRun/{{{NS}}}Style")
    add(run_style, "FontWeight",
        '=IIF(Fields!RowKind.Value = "Section" OR Fields!RowKind.Value = "Header" '
        'OR Fields!RowKind.Value = "Total", "Bold", "Normal")')
column_members = add(add(table, "TablixColumnHierarchy"), "TablixMembers")
for _ in widths:
    add(column_members, "TablixMember")
row_members = add(add(table, "TablixRowHierarchy"), "TablixMembers")
add(add(row_members, "TablixMember"), "Group", Name="DayClosingDetail")
add(table, "DataSetName", "DayClosingRows")
add(table, "Top", "2.85cm")
add(table, "Left", "0cm")
add(table, "Height", "0.48cm")
add(table, "Width", "27cm")
add(table, "Style")
add(body, "Height", "3.5cm")
add(body, "Style")
add(section, "Width", "27cm")
page = add(section, "Page")
add(page, "PageHeight", "21cm")
add(page, "PageWidth", "29.7cm")
for margin in ("Left", "Right", "Top", "Bottom"):
    add(page, f"{margin}Margin", "1cm")
add(page, "ColumnSpacing", "0.13cm")
add(page, "Style")
parameters = add(root, "ReportParameters")
for name in ("DateText", "BranchText", "CashierText", "OpeningCashText"):
    param = add(parameters, "ReportParameter", Name=name)
    add(param, "DataType", "String")
    add(param, "Prompt", name)
add(root, "Language", "en-KW")
add(root, "ConsumeContainerWhitespace", "true")
ET.SubElement(root, f"{{{RD}}}ReportUnitType").text = "Cm"

path = Path(__file__).resolve().parents[1] / "backend/src/Salon.Api/Reports/DayClosing.rdlc"
ET.indent(root, space="  ")
ET.ElementTree(root).write(path, encoding="utf-8", xml_declaration=True)
print(path)
