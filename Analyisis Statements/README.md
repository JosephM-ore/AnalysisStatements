# Family Analysis Roll-Up (Local)

This is a local web app that lets you:

- Upload one or more subsidiary account analysis statement PDFs.
- Produce a rolled-up family summary by line item.
- Optionally upload the parent statement PDF to compare differences.
- Download the roll-up as CSV.
- Run a built-in sample test from PDFs already in the project folder.
- Apply bank-style roll-up logic using statement fields:
  `Current Period Analyzed Charges`, `Current Period Credit`,
  `Analyzed Charges Due after Credit` / `Fees Passed to the Parent Account`,
  and `Average Daily Collected Balance`.
- Generate a parent-style statement layout with:
  `Balance Requirements`, `Net Earnings`, `Relationship Account Summary`,
  and grouped `Service Charge Detail`.

## 1) Start the app (no terminal needed)

Double-click:

- `Start Family Rollup Website.bat`

This starts the local server in the background and opens the site automatically.

To stop it, double-click:

- `Stop Family Rollup Website.bat`

## 1b) Optional manual start

```powershell
cd "c:\Users\chawks\Analyisis Statements"
python -m pip install --user -r requirements.txt
python app.py
```

Open `http://127.0.0.1:8091`.

## 2) Provide your 6-child + 1-parent example for calibration

Because direct access to your `g:\` location can be blocked, place a copy here:

- `sample_data/subsidiaries/` -> your child account statement PDFs
- `sample_data/parent/` -> your known final parent statement PDF

You can also just upload these directly in the web page.

If the sample PDFs are already in the project root, click:

- `Run Sample Test (Use Current Folder PDFs)`

## 3) Tune statement label mapping

The form includes an `Alias / ignore config (JSON)` textbox.

- `aliases`: maps different label wording to a single canonical roll-up line item.
- `ignore_terms`: skips header/footer noise lines.

Use your known 6-child vs parent example to tune this mapping until the `Difference` column is near zero.

## Notes

- Current parser uses PDF text extraction and line-level amount parsing.
- Relationship totals are now shown separately from service-detail line-item totals.
- You can control relationship assumptions in the form:
  `Relationship Credit Rate (%)` and `DDA Reserve Requirement (%)`.
- If your bank PDF layout uses non-text tables/scans, OCR would be needed.
