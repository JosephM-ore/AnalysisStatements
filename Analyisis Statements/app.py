import json
import re
from datetime import datetime
from decimal import Decimal, ROUND_HALF_UP
from io import BytesIO
from pathlib import Path
from typing import Any, Dict, List, Optional

from flask import Flask, render_template, request, send_file

from parser import analyze_statements, parse_statement, to_csv

BASE_DIR = Path(__file__).parent
DEFAULT_ALIAS_PATH = BASE_DIR / "config" / "default_aliases.json"
APP_PORT = 8091
APP_VERSION = "v2.16"
DEFAULT_RELATIONSHIP_CREDIT_RATE = 0.25
DEFAULT_RESERVE_PERCENT = 10.0
MAX_ADDRESS_LINES = 4
FAMILY_LEVEL_CREDIT_NOTE = (
    "Family-level earned credits and fees may not reflect actual activity due to "
    "forfeited excess credits at the account level and per-account billing without "
    "full rollup aggregation."
)

app = Flask(__name__)
LAST_ANALYSIS_RESULT: Optional[Dict[str, Any]] = None


@app.template_filter("money")
def _money_filter(value: Any) -> str:
    try:
        return f"${float(value):,.2f}"
    except Exception:
        return "$0.00"


@app.template_filter("amount")
def _amount_filter(value: Any) -> str:
    try:
        return f"{float(value):,.2f}"
    except Exception:
        return "0.00"


@app.template_filter("amount_paren")
def _amount_paren_filter(value: Any) -> str:
    try:
        amount = float(value)
        if amount < 0:
            return f"({abs(amount):,.2f})"
        return f"{amount:,.2f}"
    except Exception:
        return "0.00"


def _format_whole_amount(value: Any, negative_parentheses: bool = False) -> str:
    try:
        amount = Decimal(str(value or 0)).quantize(Decimal("1"), rounding=ROUND_HALF_UP)
        if negative_parentheses and amount < 0:
            return f"({abs(int(amount)):,})"
        return f"{int(amount):,}"
    except Exception:
        return "0"


@app.template_filter("amount_whole")
def _amount_whole_filter(value: Any) -> str:
    return _format_whole_amount(value)


@app.template_filter("amount_whole_paren")
def _amount_whole_paren_filter(value: Any) -> str:
    return _format_whole_amount(value, negative_parentheses=True)


def _load_default_alias_config() -> Dict[str, Any]:
    if DEFAULT_ALIAS_PATH.exists():
        with DEFAULT_ALIAS_PATH.open("r", encoding="utf-8") as f:
            return json.load(f)
    return {"aliases": {}, "ignore_terms": []}


def _safe_parse_alias_config(raw: str) -> Dict[str, Any]:
    try:
        parsed = json.loads(raw)
        if not isinstance(parsed, dict):
            raise ValueError("Alias config must be a JSON object.")
        parsed.setdefault("aliases", {})
        parsed.setdefault("ignore_terms", [])
        if not isinstance(parsed["aliases"], dict):
            parsed["aliases"] = {}
        if not isinstance(parsed["ignore_terms"], list):
            parsed["ignore_terms"] = []
        return parsed
    except Exception:
        return _load_default_alias_config()


def _build_comparison_rows(
    rollup: Dict[str, float], parent_items: Dict[str, float]
) -> List[Dict[str, Any]]:
    all_keys = sorted(set(rollup.keys()) | set(parent_items.keys()))
    rows: List[Dict[str, Any]] = []
    for key in all_keys:
        child_total = float(rollup.get(key, 0.0))
        parent_total = float(parent_items.get(key, 0.0))
        rows.append(
            {
                "line_item": key,
                "child_rollup": child_total,
                "parent_statement": parent_total,
                "difference": round(child_total - parent_total, 2),
            }
        )
    return rows


def _build_relationship_comparison_rows(
    child_result: Dict[str, Any], parent_statement: Dict[str, Any]
) -> List[Dict[str, Any]]:
    child_statement = child_result.get("relationship_statement", {})
    parent_metrics = parent_statement.get("metrics", {})
    parent_analyzed = (
        parent_metrics.get("current_period_analyzed_charges")
        if parent_metrics.get("current_period_analyzed_charges") is not None
        else parent_statement.get("analyzed_charges", 0.0)
    ) or 0.0
    parent_credit = parent_statement.get("earnings_credit", 0.0) or 0.0
    parent_due = (
        parent_metrics.get("total_fees_now_due")
        if parent_metrics.get("total_fees_now_due") is not None
        else parent_statement.get("analyzed_charges_due_after_credit", 0.0) or 0.0
    )
    parent_collected = parent_statement.get("average_daily_collected_balance", 0.0) or 0.0
    parent_service_fee_savings = (
        parent_metrics.get("total_service_fee_savings_due_to_special")
        if parent_metrics.get("total_service_fee_savings_due_to_special") is not None
        else 0.0
    )
    parent_service_balance_required = _parent_service_balance_required(parent_statement)

    rows = [
        {
            "metric": "Average Daily Collected Balance",
            "child_value": float(
                child_statement.get("balance_requirements", {}).get(
                    "average_daily_collected_balance", 0.0
                )
            ),
            "parent_value": float(parent_collected),
        },
        {
            "metric": "Earnings Credit",
            "child_value": float(
                child_statement.get("net_earnings", {}).get("current_period_credit", 0.0)
            ),
            "parent_value": float(parent_credit),
        },
        {
            "metric": "Analyzed Charges",
            "child_value": float(
                child_statement.get("net_earnings", {}).get(
                    "current_period_analyzed_charges", 0.0
                )
            ),
            "parent_value": float(parent_analyzed),
        },
        {
            "metric": "Fees Passed To Parent",
            "child_value": float(child_statement.get("total_fees_passed_to_parent", 0.0)),
            "parent_value": float(parent_analyzed),
        },
        {
            "metric": "Fees Due After Credit",
            "child_value": float(
                child_statement.get("net_earnings", {}).get(
                    "analyzed_charges_due_after_credit", 0.0
                )
            ),
            "parent_value": float(parent_due),
        },
        {
            "metric": "Service Balance Required",
            "child_value": float(
                child_statement.get("balance_requirements", {}).get(
                    "service_balance_required", 0.0
                )
            ),
            "parent_value": float(parent_service_balance_required or 0.0),
        },
        {
            "metric": "Total Service Fee Savings Due To Special",
            "child_value": float(
                child_statement.get(
                    "service_summary_total_service_fee_savings_due_to_special", 0.0
                )
            ),
            "parent_value": float(parent_service_fee_savings),
        },
    ]

    for row in rows:
        row["difference"] = round(row["child_value"] - row["parent_value"], 2)
    return rows


def _parent_service_balance_required(parent_statement: Dict[str, Any]) -> Optional[float]:
    metrics = parent_statement.get("metrics", {})
    candidates = [
        parent_statement.get("service_balance_required"),
        metrics.get("labeled_service_balance_required"),
        metrics.get("account_history_service_balance_required"),
    ]
    for value in candidates:
        if value is None:
            continue
        try:
            return float(value)
        except Exception:
            continue
    return None


def _to_float(raw: str, default: float) -> float:
    try:
        if raw is None or raw == "":
            return default
        return float(raw)
    except Exception:
        return default


def _clean_single_line(raw: Any, max_len: int = 120) -> str:
    value = " ".join(str(raw or "").split())
    return value[:max_len]


def _clean_address(raw: Any) -> str:
    lines: List[str] = []
    for raw_line in str(raw or "").replace("\r\n", "\n").replace("\r", "\n").split("\n"):
        line = " ".join(raw_line.split())
        if line:
            lines.append(line[:120])
        if len(lines) >= MAX_ADDRESS_LINES:
            break
    return "\n".join(lines)


def _standardize_address_lines(raw: str) -> List[str]:
    lines = [line.strip() for line in str(raw or "").splitlines() if line.strip()]
    if len(lines) != 1:
        return lines[:MAX_ADDRESS_LINES]

    street_suffixes = (
        "Ave|Avenue|Blvd|Boulevard|Cir|Circle|Ct|Court|Dr|Drive|Expy|Expressway|"
        "Hwy|Highway|Ln|Lane|Pkwy|Parkway|Pl|Place|Rd|Road|St|Street|Ter|Terrace|"
        "Trl|Trail|Way"
    )
    unit_pattern = (
        r"(?:\s+(?:Apt|Apartment|Bldg|Building|Floor|Fl|Suite|Ste|Unit|#)\s*[\w-]+)*"
    )
    match = re.match(
        rf"^(.+?\b(?:{street_suffixes})\b{unit_pattern})\s+([A-Za-z .'-]+,\s*[A-Z]{{2}}\s+\d{{5}}(?:-\d{{4}})?)$",
        lines[0],
        re.IGNORECASE,
    )
    if not match:
        return lines[:MAX_ADDRESS_LINES]

    return [match.group(1).strip(), match.group(2).strip()][:MAX_ADDRESS_LINES]


def _apply_relationship_display_fields(
    result: Dict[str, Any],
    business_name: str,
    business_address: str,
    contact_name: str,
    contact_phone: str,
) -> None:
    statement = result.get("relationship_statement")
    if not isinstance(statement, dict):
        return

    source_name = _clean_single_line(
        statement.get("source_business_name") or statement.get("business_name") or ""
    )
    statement["source_business_name"] = source_name
    statement["business_name"] = business_name or source_name
    statement["business_address"] = business_address
    statement["business_address_lines"] = _standardize_address_lines(business_address)
    statement["contact_name"] = contact_name
    statement["contact_phone"] = contact_phone


def _format_pdf_amount(value: Any, negative_parentheses: bool = False) -> str:
    try:
        amount = float(value)
        if negative_parentheses and amount < 0:
            return f"({abs(amount):,.2f})"
        return f"{amount:,.2f}"
    except Exception:
        return "0.00"


def _build_statement_pdf(result: Dict[str, Any]) -> bytes:
    from reportlab.lib import colors
    from reportlab.lib.pagesizes import letter
    from reportlab.lib.utils import ImageReader
    from reportlab.pdfbase import pdfmetrics
    from reportlab.pdfgen import canvas

    # Match table/band blue to the logo's blue tone.
    blue = colors.HexColor("#0B4EA2")
    black = colors.HexColor("#000000")
    white = colors.HexColor("#FFFFFF")

    page_w, page_h = letter
    margin = 36
    content_w = page_w - (margin * 2)
    logo_left_shift = 18
    logo_y_offset = 7
    logo_w = 180
    logo_h = 53.5
    header_block_height = 66

    out = BytesIO()
    c = canvas.Canvas(out, pagesize=letter)
    c.setTitle("Family Relationship Roll Up")

    statement = result.get("relationship_statement", {})
    balances = statement.get("balance_requirements", {})
    history_totals = statement.get("account_history_totals", {})
    earnings = statement.get("net_earnings", {})
    account_rows = statement.get("account_summary_rows", [])
    service_groups = statement.get("service_detail_groups", [])
    statement_month = "MM/YY"
    period_end = str(statement.get("period_end") or "")
    try:
        parsed_period_end = datetime.strptime(period_end, "%m/%d/%y")
        statement_month = parsed_period_end.strftime("%m/%y")
    except Exception:
        if re.fullmatch(r"\d{2}/\d{2}/\d{2}", period_end):
            statement_month = f"{period_end[:2]}/{period_end[-2:]}"

    logo_path = BASE_DIR / "static" / "sunwest-logo.png"
    logo = ImageReader(str(logo_path)) if logo_path.exists() else None

    def page_header(page_no: str) -> float:
        y_top = page_h - margin
        if logo is not None:
            c.drawImage(
                logo,
                margin - logo_left_shift,
                y_top - logo_h + logo_y_offset,
                width=logo_w,
                height=logo_h,
                preserveAspectRatio=True,
                anchor="w",
                mask="auto",
            )
        else:
            c.setFont("Helvetica-Bold", 16)
            c.setFillColor(blue)
            c.drawString(margin, y_top - 18, "Sunwest Bank")
        c.setFont("Helvetica-Bold", 10)
        c.setFillColor(black)
        c.drawRightString(page_w - margin, y_top - 8, page_no)
        return y_top - header_block_height

    def _fit_text(
        text: Any,
        font_name: str,
        font_size: float,
        max_width: float,
        min_font_size: float = 5.5,
    ) -> tuple[str, float]:
        value = str(text or "")
        if max_width <= 1:
            return "", min_font_size

        size = float(font_size)
        while size > min_font_size and pdfmetrics.stringWidth(value, font_name, size) > max_width:
            size -= 0.25

        if pdfmetrics.stringWidth(value, font_name, size) <= max_width:
            return value, size

        ellipsis = "..."
        ell_w = pdfmetrics.stringWidth(ellipsis, font_name, size)
        truncated = value
        while truncated and (pdfmetrics.stringWidth(truncated, font_name, size) + ell_w) > max_width:
            truncated = truncated[:-1]
        return ((truncated + ellipsis) if truncated else ellipsis), size

    def _wrap_pdf_text(text: str, font_name: str, font_size: float, max_width: float) -> List[str]:
        lines: List[str] = []
        current = ""
        for word in str(text or "").split():
            candidate = f"{current} {word}".strip()
            if not current or pdfmetrics.stringWidth(candidate, font_name, font_size) <= max_width:
                current = candidate
                continue
            lines.append(current)
            current = word
        if current:
            lines.append(current)
        return lines or [""]

    def _draw_cell_text(
        text: Any,
        x_left: float,
        x_right: float,
        y_baseline: float,
        align: str = "left",
        font_name: str = "Helvetica-Bold",
        font_size: float = 8,
        min_font_size: float = 5.5,
        padding: float = 4.0,
    ) -> None:
        avail = max(0.0, (x_right - x_left) - (padding * 2))
        fitted, draw_size = _fit_text(text, font_name, font_size, avail, min_font_size)
        c.setFont(font_name, draw_size)
        c.setFillColor(black)
        text_w = pdfmetrics.stringWidth(fitted, font_name, draw_size)

        if align == "right":
            x = x_right - padding - text_w
        elif align == "center":
            x = x_left + ((x_right - x_left - text_w) / 2.0)
        else:
            x = x_left + padding
        c.drawString(x, y_baseline, fitted)

    def draw_band(x: float, y: float, width: float, title: str) -> float:
        band_h = 14
        c.setFillColor(blue)
        c.rect(x, y - band_h, width, band_h, stroke=0, fill=1)
        c.setFillColor(white)
        c.setFont("Helvetica-Bold", 9)
        c.drawCentredString(x + (width / 2), y - 10.5, title.upper())
        return y - band_h

    def draw_plain_title(x: float, y: float, width: float, title: str) -> float:
        title_h = 14
        c.setFillColor(blue)
        c.rect(x, y - title_h, width, title_h, stroke=0, fill=1)
        c.setFillColor(white)
        c.setFont("Helvetica-Bold", 9)
        c.drawCentredString(x + (width / 2), y - 10.5, title.upper())
        return y - title_h

    def draw_family_credit_note(x: float, y: float, width: float) -> float:
        font_name = "Helvetica-Bold"
        font_size = 6.7
        leading = 7.2
        note_x = x + 18
        note_y = y - 8
        note_width = width - 24
        lines = _wrap_pdf_text(f"*{FAMILY_LEVEL_CREDIT_NOTE}", font_name, font_size, note_width)
        c.setFillColor(black)
        c.setFont(font_name, font_size)
        for idx, line in enumerate(lines):
            c.drawString(note_x, note_y - (idx * leading), line)
        return note_y - (len(lines) * leading) - 1

    def draw_two_col_box(
        x: float,
        y: float,
        width: float,
        rows: List[tuple[str, str]],
        row_h: float = 13.0,
        row_heights: Optional[List[float]] = None,
    ) -> float:
        label_w = width * 0.72
        heights = row_heights or [row_h] * len(rows)
        total_h = sum(heights)
        c.setStrokeColor(blue)
        c.rect(x, y - total_h, width, total_h, stroke=1, fill=0)

        row_top = y
        for i, (label, value) in enumerate(rows):
            row_h_actual = heights[i] if i < len(heights) else row_h
            row_bottom = row_top - row_h_actual
            label_lines = str(label or "").splitlines() or [""]
            if len(label_lines) == 1:
                _draw_cell_text(
                    label_lines[0],
                    x,
                    x + label_w,
                    row_bottom + 3.5,
                    align="left",
                    font_name="Helvetica-Bold",
                    font_size=8.7,
                )
            else:
                first_baseline = row_top - 10.0
                multiline_gap = 8.4
                for line_idx, line in enumerate(label_lines[:2]):
                    _draw_cell_text(
                        line,
                        x,
                        x + label_w,
                        first_baseline - (line_idx * multiline_gap),
                        align="left",
                        font_name="Helvetica-Bold",
                        font_size=8.4,
                    )
            value_baseline = first_baseline if len(label_lines) > 1 else row_bottom + 3.5
            _draw_cell_text(
                value,
                x + label_w,
                x + width,
                value_baseline,
                align="right",
                font_name="Helvetica-Bold",
                font_size=8.7,
            )
            row_top -= row_h_actual
        return y - total_h

    def draw_table(
        x: float,
        y: float,
        width: float,
        headers: List[str],
        rows: List[List[str]],
        col_widths: List[float],
        row_h: float = 12.0,
        header_h: float = 20.0,
        font_size: float = 8.0,
        header_font_size: float = 8.0,
        draw_vertical_lines: bool = False,
        draw_row_lines: bool = False,
        bold_first_col: bool = True,
        header_alignments: Optional[List[str]] = None,
        emphasize_rows_starting_with: Optional[List[str]] = None,
    ) -> float:
        assert len(headers) == len(col_widths)
        usable_w = sum(col_widths)
        if usable_w <= 0:
            return y

        scale = width / usable_w
        scaled_cols = [w * scale for w in col_widths]
        table_h = header_h + (row_h * len(rows))
        c.setStrokeColor(blue)
        c.rect(x, y - table_h, width, table_h, stroke=1, fill=0)

        if draw_vertical_lines:
            col_x = x
            for i in range(len(scaled_cols) - 1):
                col_x += scaled_cols[i]
                c.line(col_x, y, col_x, y - table_h)

        c.setFillColor(black)
        if header_h > 0:
            cur_x = x
            for i, head in enumerate(headers):
                cell_w = scaled_cols[i]
                header_align = (
                    header_alignments[i]
                    if header_alignments and i < len(header_alignments)
                    else "center"
                )
                header_padding = 4.0 if header_align == "right" else 2.0
                head_lines = str(head or "").splitlines() or [""]
                line_gap = max(5.7, header_font_size + 0.2)
                block_h = line_gap * len(head_lines)
                first_baseline = y - ((header_h - block_h) / 2.0) - header_font_size
                for line_idx, line in enumerate(head_lines):
                    _draw_cell_text(
                        line,
                        cur_x,
                        cur_x + cell_w,
                        first_baseline - (line_idx * line_gap),
                        align=header_align,
                        font_size=header_font_size,
                        min_font_size=5.0,
                        padding=header_padding,
                    )
                cur_x += cell_w

        c.setFillColor(black)
        emphasize_prefixes = [p.lower() for p in (emphasize_rows_starting_with or [])]
        for r_idx, row in enumerate(rows):
            row_top = y - header_h - (r_idx * row_h)
            row_bottom = row_top - row_h
            if draw_row_lines and r_idx > 0:
                c.line(x, row_top, x + width, row_top)

            row_first = str(row[0]) if row else ""
            emphasize_row = any(row_first.lower().startswith(p) for p in emphasize_prefixes)
            cur_x = x
            for c_idx, value in enumerate(row):
                cell_w = scaled_cols[c_idx]
                align = "left" if c_idx == 0 else "right"
                pad = 4.0 if c_idx == 0 else 3.5
                font_name = "Helvetica"
                if emphasize_row or (bold_first_col and c_idx == 0):
                    font_name = "Helvetica-Bold"
                _draw_cell_text(
                    value,
                    cur_x,
                    cur_x + cell_w,
                    row_bottom + 3.5,
                    align=align,
                    font_name=font_name,
                    font_size=font_size,
                    min_font_size=5.5,
                    padding=pad,
                )
                cur_x += cell_w

        return y - table_h

    # Page 1
    y = page_header("Page 1 of 2")
    business_name = str(statement.get("business_name") or "").strip()
    contact_name = str(statement.get("contact_name") or "").strip()
    contact_phone = str(statement.get("contact_phone") or "").strip()
    address_lines = [
        str(line).strip()
        for line in statement.get("business_address_lines", [])
        if str(line).strip()
    ][:MAX_ADDRESS_LINES]
    left_meta_width = content_w - 190
    left_meta_lines = [
        (business_name or "Business Name", "Helvetica", 8.0),
    ] + [(line, "Helvetica", 7.5) for line in address_lines]
    for idx, (text, font_name, font_size) in enumerate(left_meta_lines):
        fitted, draw_size = _fit_text(text, font_name, font_size, left_meta_width, 5.5)
        c.setFont(font_name, draw_size)
        c.setFillColor(black)
        c.drawString(margin, y - 2 - (idx * 12), fitted)

    c.setFont("Helvetica", 8)
    c.setFillColor(black)
    if statement.get("period_end"):
        c.drawRightString(page_w - margin, y - 2, f'Statement Date: {statement.get("period_end")}')
    c.drawRightString(
        page_w - margin,
        y - 14,
        f"Contact: {contact_name or 'N/A'}",
    )
    c.drawRightString(
        page_w - margin,
        y - 26,
        f"Phone: {contact_phone or 'N/A'}",
    )

    y -= max(32, (len(left_meta_lines) * 12) + 8)
    title_h = 64
    c.setStrokeColor(blue)
    c.rect(margin, y - title_h, content_w, title_h, stroke=1, fill=0)
    c.setFont("Helvetica-Bold", 14)
    c.drawCentredString(page_w / 2, y - 18, "FAMILY RELATIONSHIP ROLL UP")
    if statement.get("period_start") and statement.get("period_end"):
        c.setFont("Helvetica", 9)
        c.drawCentredString(
            page_w / 2,
            y - 39,
            f'FOR THE PERIOD {statement.get("period_start")} THROUGH {statement.get("period_end")}',
        )
    c.setFont("Helvetica", 9)
    c.drawCentredString(
        page_w / 2,
        y - 55,
        "Accounts included in the Family: Relationship Account Summary",
    )

    y -= title_h + 14
    col_gap = 8
    half_w = (content_w - col_gap) / 2

    left_y = draw_plain_title(margin, y, half_w, "Balance Requirements")
    left_rows = [
        ("Average Daily Book Balance", _format_pdf_amount(balances.get("average_daily_book_balance", 0))),
        ("Less Average Daily Float", _format_pdf_amount(balances.get("less_average_daily_float", 0))),
        (
            "Average Daily Collected Balance",
            _format_pdf_amount(balances.get("average_daily_collected_balance", 0)),
        ),
        (
            f'Less DDA Balance Reserve\nRequirement ({statement.get("relationship_reserve_percent", 0):.5f})',
            _format_pdf_amount(balances.get("dda_balance_reserve", 0)),
        ),
        ("Balance to Support Services", _format_pdf_amount(balances.get("balance_to_support_services", 0))),
    ]
    left_bottom = draw_two_col_box(
        margin,
        left_y,
        half_w,
        left_rows,
        row_h=13.5,
        row_heights=[13.5, 13.5, 13.5, 22.0, 13.5],
    )

    right_x = margin + half_w + col_gap
    right_y = draw_plain_title(right_x, y, half_w, "Net Earnings")
    right_rows = [
        (
            "Current Period Credit",
            _format_pdf_amount(earnings.get("current_period_credit", 0)),
        ),
        (
            "Current Period Analyzed Charges",
            _format_pdf_amount(earnings.get("current_period_analyzed_charges", 0)),
        ),
        (
            "Analyzed Charges Due after Credit*",
            _format_pdf_amount(earnings.get("analyzed_charges_due_after_credit", 0)),
        ),
        ("Total Fees Now Due", _format_pdf_amount(earnings.get("total_fees_now_due", 0))),
    ]
    right_bottom = draw_two_col_box(right_x, right_y, half_w, right_rows)
    note_bottom = draw_family_credit_note(right_x, right_bottom, half_w)
    y = min(left_bottom, note_bottom) - 10

    y = draw_band(margin, y, content_w, "Relationship Account Summary")
    account_headers = [
        "Account\nNumber",
        "Average\nLedger\nBalance",
        "Average\nAvailable\nBalance",
        "Earned\nCredit",
        "Activity\nCharge",
        "Analysis\nPosition",
    ]
    account_table_rows: List[List[str]] = []
    for row in account_rows:
        account_table_rows.append(
            [
                str(row.get("account_id", "")),
                _format_pdf_amount(row.get("average_ledger_balance", 0)),
                _format_pdf_amount(row.get("average_available_balance", 0)),
                _format_pdf_amount(row.get("earned_credit", 0)),
                _format_pdf_amount(row.get("activity_charge", 0)),
                _format_pdf_amount(row.get("analysis_position", 0)),
            ]
        )

    draw_table(
        margin,
        y,
        content_w,
        account_headers,
        account_table_rows,
        [17, 17, 17, 16, 16, 17],
        row_h=13,
        header_h=28,
        font_size=8.0,
        header_font_size=7.5,
        draw_vertical_lines=False,
        draw_row_lines=False,
        bold_first_col=True,
        header_alignments=["left", "right", "right", "right", "right", "right"],
    )

    c.setFont("Helvetica-Bold", 10)
    c.drawCentredString(page_w / 2, margin - 6, "sunwestbank.com | Member FDIC")
    c.showPage()

    # Page 2
    y = page_header("Page 2 of 2")
    y = draw_band(margin, y - 4, content_w, "Service Charge Detail")

    service_headers = ["", "VOLUME", "UNIT\nPRICE", "SERVICE\nCHARGE"]
    service_col_widths = [56, 14, 14, 16]
    min_y_for_summary = 210
    truncated = False

    for group in service_groups:
        if y < min_y_for_summary:
            truncated = True
            break

        rows: List[List[str]] = []
        rows.append([group.get("category", ""), "", "", ""])
        for row in group.get("rows", []):
            if y - (12 * (len(rows) + 2)) < min_y_for_summary:
                truncated = True
                break
            rows.append(
                [
                    "    " + str(row.get("line_item", "")),
                    str(row.get("volume_display", "")),
                    str(row.get("unit_price_display", "")),
                    _format_pdf_amount(row.get("charge", 0)),
                ]
            )
        rows.append(["Subtotal " + str(group.get("category", "")), "", "", _format_pdf_amount(group.get("subtotal", 0))])

        y = draw_table(
            margin,
            y,
            content_w,
            service_headers,
            rows,
            service_col_widths,
            row_h=12,
            header_h=16,
            font_size=8.0,
            header_font_size=8.0,
            draw_vertical_lines=False,
            draw_row_lines=False,
            bold_first_col=False,
            header_alignments=["left", "right", "right", "right"],
            emphasize_rows_starting_with=[
                str(group.get("category", "")),
                "subtotal",
                "total",
            ],
        )
        y -= 6
        if truncated:
            break

    if truncated:
        c.setFont("Helvetica-Bold", 8)
        c.drawString(margin + 4, y - 8, "*Additional service charge rows omitted from PDF export.")
        y -= 16

    y = draw_band(margin, y - 2, content_w, "Service Summary")
    summary_rows = [
        ["Total Activity Charges", _format_pdf_amount(statement.get("service_detail_total_activity_charges", 0))],
        [
            "Total Service Fee Savings due to Special",
            _format_pdf_amount(statement.get("service_summary_total_service_fee_savings_due_to_special", 0)),
        ],
    ]
    y = draw_table(
        margin,
        y,
        content_w,
        ["", ""],
        summary_rows,
        [75, 25],
        row_h=12,
        header_h=0,
        font_size=8.0,
        header_font_size=8.0,
        draw_vertical_lines=False,
        draw_row_lines=False,
        bold_first_col=True,
        emphasize_rows_starting_with=["total"],
    )

    y -= 8
    y = draw_band(margin, y, content_w, "Account History")
    history_headers = [
        "MM/YY",
        "Average\nLedger\nBalance",
        "Balance\nSupporting\nServices",
        "Service\nBalance\nRequired",
        "Excess/\nDeficit\nBalance",
        "Earnings\nAllowance",
        "Analyzed\nCharges",
        "Ttl Fees\nDue This\nStatement",
    ]
    support = float(
        history_totals.get(
            "balance_supporting_services",
            balances.get("balance_to_support_services", 0),
        )
        or 0
    )
    service_required = float(
        history_totals.get(
            "service_balance_required",
            balances.get("service_balance_required", support),
        )
        or 0
    )
    ledger = float(
        history_totals.get(
            "average_ledger_balance",
            balances.get("average_daily_book_balance", 0),
        )
        or 0
    )
    excess = float(
        history_totals.get("excess_deficit_balance", ledger - service_required) or 0
    )
    history_rows = [
        [
            statement_month,
            _format_whole_amount(ledger),
            _format_whole_amount(support),
            _format_whole_amount(service_required),
            _format_whole_amount(excess, negative_parentheses=True),
            _format_whole_amount(earnings.get("current_period_credit", 0)),
            _format_whole_amount(earnings.get("current_period_analyzed_charges", 0)),
            _format_whole_amount(earnings.get("total_fees_now_due", 0)),
        ],
        [
            "YTD",
            _format_whole_amount(ledger),
            _format_whole_amount(support),
            _format_whole_amount(service_required),
            _format_whole_amount(excess, negative_parentheses=True),
            _format_whole_amount(earnings.get("current_period_credit", 0)),
            _format_whole_amount(earnings.get("current_period_analyzed_charges", 0)),
            _format_whole_amount(earnings.get("total_fees_now_due", 0)),
        ],
    ]
    draw_table(
        margin,
        y,
        content_w,
        history_headers,
        history_rows,
        [8, 14, 14, 14, 14, 12, 12, 12],
        row_h=13,
        header_h=28,
        font_size=7.5,
        header_font_size=6.7,
        draw_vertical_lines=False,
        draw_row_lines=False,
        bold_first_col=True,
        header_alignments=["left", "right", "right", "right", "right", "right", "right", "right"],
    )

    c.setFont("Helvetica-Bold", 10)
    c.drawCentredString(page_w / 2, margin - 6, "sunwestbank.com | Member FDIC")
    c.showPage()
    c.save()
    out.seek(0)
    return out.getvalue()


@app.route("/", methods=["GET"])
def index() -> str:
    default_config = _load_default_alias_config()
    return render_template(
        "index.html",
        app_version=APP_VERSION,
        alias_json=json.dumps(default_config, indent=2),
        relationship_credit_rate=DEFAULT_RELATIONSHIP_CREDIT_RATE,
        relationship_reserve_percent=DEFAULT_RESERVE_PERCENT,
        relationship_business_name="",
        relationship_business_address="",
        relationship_contact_name="",
        relationship_contact_phone="",
        result=None,
        parent_result=None,
        line_item_comparison_rows=[],
        relationship_comparison_rows=[],
        rollup_csv="",
        error=None,
    )


@app.route("/healthz", methods=["GET"])
def healthz() -> tuple[Dict[str, str], int]:
    return {"status": "ok", "version": APP_VERSION}, 200


@app.route("/analyze-sample", methods=["POST"])
def analyze_sample() -> str:
    global LAST_ANALYSIS_RESULT
    alias_config = _load_default_alias_config()
    relationship_credit_rate = DEFAULT_RELATIONSHIP_CREDIT_RATE
    relationship_reserve_percent = DEFAULT_RESERVE_PERCENT
    relationship_business_name = _clean_single_line(
        request.form.get("relationship_business_name", "")
    )
    relationship_business_address = _clean_address(
        request.form.get("relationship_business_address", "")
    )
    relationship_contact_name = _clean_single_line(
        request.form.get("relationship_contact_name", "")
    )
    relationship_contact_phone = _clean_single_line(
        request.form.get("relationship_contact_phone", "")
    )
    child_paths = sorted(BASE_DIR.glob("Subsidiary Account Analysis Statement *.pdf"))
    parent_paths = sorted(BASE_DIR.glob("Family Parent Analysis Statement *.pdf"))

    if not child_paths:
        return render_template(
            "index.html",
            app_version=APP_VERSION,
            alias_json=json.dumps(alias_config, indent=2),
            relationship_credit_rate=relationship_credit_rate,
            relationship_reserve_percent=relationship_reserve_percent,
            relationship_business_name=relationship_business_name,
            relationship_business_address=relationship_business_address,
            relationship_contact_name=relationship_contact_name,
            relationship_contact_phone=relationship_contact_phone,
            result=None,
            parent_result=None,
            line_item_comparison_rows=[],
            relationship_comparison_rows=[],
            rollup_csv="",
            error="No sample subsidiary PDFs found in this folder.",
        )

    try:
        child_payloads = [(p.name, p.read_bytes()) for p in child_paths]
        result = analyze_statements(
            child_payloads,
            alias_config,
            relationship_credit_rate_percent=relationship_credit_rate,
            relationship_reserve_percent=relationship_reserve_percent,
        )
        _apply_relationship_display_fields(
            result,
            relationship_business_name,
            relationship_business_address,
            relationship_contact_name,
            relationship_contact_phone,
        )
        parent_result: Optional[Dict[str, Any]] = None
        line_item_comparison_rows: List[Dict[str, Any]] = []
        relationship_comparison_rows: List[Dict[str, Any]] = []
        if parent_paths:
            parent_path = parent_paths[0]
            parsed_parent = parse_statement(
                filename=parent_path.name,
                pdf_bytes=parent_path.read_bytes(),
                alias_config=alias_config,
            )
            parent_result = parsed_parent
            line_item_comparison_rows = _build_comparison_rows(
                result["rollup"], parsed_parent["items"]
            )
            relationship_comparison_rows = _build_relationship_comparison_rows(
                result, parsed_parent
            )
        LAST_ANALYSIS_RESULT = result
        rollup_csv = to_csv(result)
    except Exception as exc:
        return render_template(
            "index.html",
            app_version=APP_VERSION,
            alias_json=json.dumps(alias_config, indent=2),
            relationship_credit_rate=relationship_credit_rate,
            relationship_reserve_percent=relationship_reserve_percent,
            relationship_business_name=relationship_business_name,
            relationship_business_address=relationship_business_address,
            relationship_contact_name=relationship_contact_name,
            relationship_contact_phone=relationship_contact_phone,
            result=None,
            parent_result=None,
            line_item_comparison_rows=[],
            relationship_comparison_rows=[],
            rollup_csv="",
            error=f"Failed to parse sample files: {exc}",
        )
    return render_template(
        "index.html",
        app_version=APP_VERSION,
        alias_json=json.dumps(alias_config, indent=2),
        relationship_credit_rate=relationship_credit_rate,
        relationship_reserve_percent=relationship_reserve_percent,
        relationship_business_name=result.get("relationship_statement", {}).get(
            "business_name", ""
        ),
        relationship_business_address=result.get("relationship_statement", {}).get(
            "business_address", ""
        ),
        relationship_contact_name=result.get("relationship_statement", {}).get(
            "contact_name", ""
        ),
        relationship_contact_phone=result.get("relationship_statement", {}).get(
            "contact_phone", ""
        ),
        result=result,
        parent_result=parent_result,
        line_item_comparison_rows=line_item_comparison_rows,
        relationship_comparison_rows=relationship_comparison_rows,
        rollup_csv=rollup_csv,
        error=None,
    )


@app.route("/analyze", methods=["POST"])
def analyze() -> str:
    global LAST_ANALYSIS_RESULT
    child_files = request.files.getlist("child_pdfs")
    parent_file = request.files.get("parent_pdf")
    alias_json_raw = request.form.get("alias_json", "")
    alias_config = _safe_parse_alias_config(alias_json_raw)
    relationship_credit_rate = _to_float(
        request.form.get("relationship_credit_rate"), DEFAULT_RELATIONSHIP_CREDIT_RATE
    )
    relationship_reserve_percent = _to_float(
        request.form.get("relationship_reserve_percent"), DEFAULT_RESERVE_PERCENT
    )
    relationship_business_name = _clean_single_line(
        request.form.get("relationship_business_name", "")
    )
    relationship_business_address = _clean_address(
        request.form.get("relationship_business_address", "")
    )
    relationship_contact_name = _clean_single_line(
        request.form.get("relationship_contact_name", "")
    )
    relationship_contact_phone = _clean_single_line(
        request.form.get("relationship_contact_phone", "")
    )

    if not child_files or all(not f.filename for f in child_files):
        return render_template(
            "index.html",
            app_version=APP_VERSION,
            alias_json=json.dumps(alias_config, indent=2),
            relationship_credit_rate=relationship_credit_rate,
            relationship_reserve_percent=relationship_reserve_percent,
            relationship_business_name=relationship_business_name,
            relationship_business_address=relationship_business_address,
            relationship_contact_name=relationship_contact_name,
            relationship_contact_phone=relationship_contact_phone,
            result=None,
            parent_result=None,
            line_item_comparison_rows=[],
            relationship_comparison_rows=[],
            rollup_csv="",
            error="Upload at least one subsidiary statement PDF.",
        )

    try:
        child_payloads: List[tuple[str, bytes]] = []
        for f in child_files:
            if not f.filename:
                continue
            child_payloads.append((f.filename, f.read()))
        result = analyze_statements(
            child_payloads,
            alias_config,
            relationship_credit_rate_percent=relationship_credit_rate,
            relationship_reserve_percent=relationship_reserve_percent,
        )
        _apply_relationship_display_fields(
            result,
            relationship_business_name,
            relationship_business_address,
            relationship_contact_name,
            relationship_contact_phone,
        )
        parent_result: Optional[Dict[str, Any]] = None
        line_item_comparison_rows: List[Dict[str, Any]] = []
        relationship_comparison_rows: List[Dict[str, Any]] = []
        if parent_file and parent_file.filename:
            parsed_parent = parse_statement(
                filename=parent_file.filename,
                pdf_bytes=parent_file.read(),
                alias_config=alias_config,
            )
            parent_result = parsed_parent
            line_item_comparison_rows = _build_comparison_rows(
                result["rollup"], parsed_parent["items"]
            )
            relationship_comparison_rows = _build_relationship_comparison_rows(
                result, parsed_parent
            )
        LAST_ANALYSIS_RESULT = result
        rollup_csv = to_csv(result)
    except Exception as exc:
        return render_template(
            "index.html",
            app_version=APP_VERSION,
            alias_json=json.dumps(alias_config, indent=2),
            relationship_credit_rate=relationship_credit_rate,
            relationship_reserve_percent=relationship_reserve_percent,
            relationship_business_name=relationship_business_name,
            relationship_business_address=relationship_business_address,
            relationship_contact_name=relationship_contact_name,
            relationship_contact_phone=relationship_contact_phone,
            result=None,
            parent_result=None,
            line_item_comparison_rows=[],
            relationship_comparison_rows=[],
            rollup_csv="",
            error=f"Failed to parse statements: {exc}",
        )
    return render_template(
        "index.html",
        app_version=APP_VERSION,
        alias_json=json.dumps(alias_config, indent=2),
        relationship_credit_rate=relationship_credit_rate,
        relationship_reserve_percent=relationship_reserve_percent,
        relationship_business_name=result.get("relationship_statement", {}).get(
            "business_name", ""
        ),
        relationship_business_address=result.get("relationship_statement", {}).get(
            "business_address", ""
        ),
        relationship_contact_name=result.get("relationship_statement", {}).get(
            "contact_name", ""
        ),
        relationship_contact_phone=result.get("relationship_statement", {}).get(
            "contact_phone", ""
        ),
        result=result,
        parent_result=parent_result,
        line_item_comparison_rows=line_item_comparison_rows,
        relationship_comparison_rows=relationship_comparison_rows,
        rollup_csv=rollup_csv,
        error=None,
    )


@app.route("/download-statement-pdf", methods=["GET"])
def download_statement_pdf():
    if not LAST_ANALYSIS_RESULT:
        default_config = _load_default_alias_config()
        return render_template(
            "index.html",
            app_version=APP_VERSION,
            alias_json=json.dumps(default_config, indent=2),
            relationship_credit_rate=DEFAULT_RELATIONSHIP_CREDIT_RATE,
            relationship_reserve_percent=DEFAULT_RESERVE_PERCENT,
            relationship_business_name="",
            relationship_business_address="",
            relationship_contact_name="",
            relationship_contact_phone="",
            result=None,
            parent_result=None,
            line_item_comparison_rows=[],
            relationship_comparison_rows=[],
            rollup_csv="",
            error="Run Build Roll-Up (or Sample Test) first, then download the statement PDF.",
        )

    pdf_data = _build_statement_pdf(LAST_ANALYSIS_RESULT)
    return send_file(
        BytesIO(pdf_data),
        mimetype="application/pdf",
        as_attachment=True,
        download_name="family_parent_analysis_statement.pdf",
    )


if __name__ == "__main__":
    app.run(host="127.0.0.1", port=APP_PORT, debug=False)
