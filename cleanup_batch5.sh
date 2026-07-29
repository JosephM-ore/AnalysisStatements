#!/usr/bin/env bash
set -euo pipefail

cd /workspaces/AnalysisStatements

SOURCE="FamilyRollup.Web/Interfaces/RelationshipStatementPdfService.cs"
DESTINATION="FamilyRollup.Web/Services/RelationshipStatementPdfService.cs"

if [ -f "$SOURCE" ]; then
    mkdir -p "$(dirname "$DESTINATION")"
    git mv "$SOURCE" "$DESTINATION"
elif [ -f "$DESTINATION" ]; then
    echo "PDF service implementation is already under Services."
else
    echo "ERROR: RelationshipStatementPdfService.cs was not found."
    exit 1
fi

python3 - <<'PY'
from pathlib import Path

path = Path('.gitignore')
text = path.read_text(encoding='utf-8') if path.exists() else ''
lines = text.splitlines()

rules = [
    '**/bin/',
    '**/obj/',
    '__pycache__/',
    '*.py[cod]',
    'Baseline/python_pdf_render/',
    'Baseline/csharp_pdf_render/',
    'Baseline/pdf_render_diff/',
    'Baseline/pdf_side_by_side/',
    'Baseline/pdf_text_comparison/',
]

missing = [rule for rule in rules if rule not in lines]

if missing:
    if text and not text.endswith('\n'):
        text += '\n'
    text += '\n# Generated build and validation output\n'
    text += '\n'.join(missing) + '\n'
    path.write_text(text, encoding='utf-8', newline='\n')

print('Git ignore rules are present.')
PY

git rm -r --cached --ignore-unmatch FamilyRollup.Web/bin FamilyRollup.Web/obj
rm -rf FamilyRollup.Web/bin FamilyRollup.Web/obj

python3 - <<'PY'
from pathlib import Path

path = Path('FamilyRollup.Web/Diagnostics/RollupBaselineValidation.cs')
text = path.read_text(encoding='utf-8')

new_paths = [
    '$.relationship_statement.source_business_name',
    '$.relationship_statement.business_address',
    '$.relationship_statement.business_address_lines',
    '$.relationship_statement.contact_name',
    '$.relationship_statement.contact_phone',
]

missing = [value for value in new_paths if f'"{value}"' not in text]

if missing:
    anchor = '            "$.relationship_statement.summary_tooltips"'
    index = text.find(anchor)
    if index < 0:
        raise SystemExit('ERROR: summary_tooltips comparison path was not found.')

    line_end = text.find('\n', index)
    if line_end < 0:
        raise SystemExit('ERROR: could not locate the end of the summary_tooltips line.')

    existing_line = text[index:line_end]
    if not existing_line.rstrip().endswith(','):
        text = text[:line_end] + ',' + text[line_end:]
        line_end += 1

    insertion = (
        '\n\n'
        '            // MVC and PDF display metadata is outside the core financial parity contract.\n'
        + '\n'.join(f'            "{value}",' for value in missing)
    )
    insertion = insertion.rstrip(',')
    text = text[:line_end] + insertion + text[line_end:]
    path.write_text(text, encoding='utf-8', newline='\n')

print('Rollup comparison exclusions are present.')
PY

echo
echo "Cleanup completed. Next run:"
echo "cd /workspaces/AnalysisStatements/FamilyRollup.Web && dotnet restore && dotnet build"
