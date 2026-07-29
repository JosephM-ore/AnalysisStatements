#!/usr/bin/env python3
from pathlib import Path

path = Path('/workspaces/AnalysisStatements/FamilyRollup.Web/Diagnostics/RollupBaselineValidation.cs')
text = path.read_text(encoding='utf-8')

old_expected = '''        foreach (var property in expectedProperties)
        {
            var propertyPath =
                $"{path}.{property.Key}";

            if (!actualProperties.TryGetValue(
'''
new_expected = '''        foreach (var property in expectedProperties)
        {
            var propertyPath =
                $"{path}.{property.Key}";

            if (IgnoredComparisonPaths.Contains(propertyPath))
            {
                continue;
            }

            if (!actualProperties.TryGetValue(
'''
old_actual = '''        foreach (var property in actualProperties)
        {
            if (expectedProperties.ContainsKey(property.Key))
            {
                continue;
            }

            differences.Add(
                $"{path}.{property.Key}: " +
                "unexpected property in C# snapshot.");
        }
'''
new_actual = '''        foreach (var property in actualProperties)
        {
            var propertyPath =
                $"{path}.{property.Key}";

            if (IgnoredComparisonPaths.Contains(propertyPath))
            {
                continue;
            }

            if (expectedProperties.ContainsKey(property.Key))
            {
                continue;
            }

            differences.Add(
                $"{propertyPath}: " +
                "unexpected property in C# snapshot.");
        }
'''

if old_expected not in text:
    raise SystemExit('ERROR: Expected-property loop was not found. No changes were made.')
if old_actual not in text:
    raise SystemExit('ERROR: Actual-property loop was not found. No changes were made.')

text = text.replace(old_expected, new_expected, 1)
text = text.replace(old_actual, new_actual, 1)
path.write_text(text, encoding='utf-8', newline='\n')
print(f'Updated: {path}')
print('Ignored paths now apply to missing and unexpected object properties.')
