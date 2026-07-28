import csv
import io
import math
import re
from collections import defaultdict
from datetime import datetime
from decimal import Decimal, ROUND_HALF_UP
from typing import Any, Dict, Iterable, List, Optional, Tuple

from pypdf import PdfReader

CURRENCY_TOKEN = re.compile(
    r"^\(?[+-]?\$?\d[\d,]*(?:\.\d+)?\)?-?(?:CR|DR)?$",
    flags=re.IGNORECASE,
)
NUMBER_TOKEN = re.compile(r"^[+-]?\d[\d,]*(?:\.\d+)?$")
ALPHA_TOKEN = re.compile(r"[a-zA-Z]")
RATE_IN_LABEL = re.compile(r"\(\s*([0-9]+(?:\.[0-9]+)?)\s*%\)")
PERIOD_PATTERN = re.compile(
    r"FOR THE PERIOD\s+(\d{2}/\d{2}/\d{2})\s+THROUGH\s+(\d{2}/\d{2}/\d{2})",
    flags=re.IGNORECASE,
)
ACCOUNT_HISTORY_PERIOD_PATTERN = re.compile(r"\d{2}/(?:\d{2}|\d{4})")

SERVICE_HEADERS = {
    "SERVICE CHARGE DETAIL",
    "UNIT",
    "SERVICE",
    "MONTHLY SERVICE CHARGES",
    "VOLUME",
    "PRICE",
    "CHARGE",
    "#ERROR",
}

def _normalize_whitespace(text: str) -> str:
    return re.sub(r"\s+", " ", text).strip()


def _line_records(text: str) -> List[Dict[str, Any]]:
    records: List[Dict[str, Any]] = []
    for raw in text.splitlines():
        if not raw.strip():
            continue
        indent = len(raw) - len(raw.lstrip(" "))
        clean = _normalize_whitespace(raw)
        records.append(
            {
                "raw": raw.rstrip(),
                "clean": clean,
                "upper": clean.upper(),
                "indent": indent,
            }
        )
    return records


def _extract_text(pdf_bytes: bytes) -> str:
    reader = PdfReader(io.BytesIO(pdf_bytes))
    return "\n".join((page.extract_text() or "") for page in reader.pages)


def _to_amount(token: str) -> float:
    cleaned = _normalize_whitespace(token).upper().replace("$", "").replace(",", "")
    if not cleaned:
        raise ValueError("Empty amount token")

    sign = 1.0
    if cleaned.endswith("CR"):
        sign *= -1.0
        cleaned = cleaned[:-2].strip()
    elif cleaned.endswith("DR"):
        cleaned = cleaned[:-2].strip()

    if cleaned.endswith("-"):
        sign *= -1.0
        cleaned = cleaned[:-1].strip()

    if cleaned.startswith("-"):
        sign *= -1.0
        cleaned = cleaned[1:].strip()
    elif cleaned.startswith("+"):
        cleaned = cleaned[1:].strip()

    if cleaned.startswith("(") and cleaned.endswith(")"):
        sign *= -1.0
        cleaned = cleaned[1:-1].strip()

    if not re.fullmatch(r"\d+\.\d{2,4}", cleaned):
        raise ValueError(f"Invalid amount token: {token}")
    return sign * float(cleaned)


def _try_to_amount(token: str) -> Optional[float]:
    try:
        return _to_amount(token)
    except Exception:
        return None


def _to_number(token: str) -> float:
    cleaned = _normalize_whitespace(token).replace(",", "")
    if not re.fullmatch(r"[+-]?\d+(?:\.\d+)?", cleaned):
        raise ValueError(f"Invalid number token: {token}")
    return float(cleaned)


def _try_to_number(token: str) -> Optional[float]:
    try:
        return _to_number(token)
    except Exception:
        return None


def _try_to_history_amount(token: str) -> Optional[float]:
    cleaned = _normalize_whitespace(token).replace(",", "")
    if not cleaned:
        return None

    sign = 1.0
    if cleaned.startswith("(") and cleaned.endswith(")"):
        sign = -1.0
        cleaned = cleaned[1:-1].strip()

    if not re.fullmatch(r"[+-]?\d+(?:\.\d+)?", cleaned):
        return None
    return sign * float(cleaned)


def _history_amounts_from_line(line: str) -> List[float]:
    values: List[float] = []
    for token in _normalize_whitespace(line).split():
        amount = _try_to_history_amount(token)
        if amount is not None:
            values.append(amount)
    return values


def _to_cents(value: Any) -> int:
    try:
        quantized = Decimal(str(value or 0)).quantize(
            Decimal("0.01"), rounding=ROUND_HALF_UP
        )
    except Exception:
        return 0
    return int(quantized * 100)


def _is_numeric_token(token: str) -> bool:
    return NUMBER_TOKEN.fullmatch(token) is not None or CURRENCY_TOKEN.fullmatch(token) is not None


def _to_row_numeric(token: str) -> Optional[float]:
    number = _try_to_number(token)
    if number is not None:
        return number
    return _try_to_amount(token)


def _looks_like_noise(label: str, ignore_terms: Iterable[str]) -> bool:
    if len(label) < 3:
        return True
    low = label.lower()
    if re.fullmatch(r"[\d/\-\. ]+", low):
        return True
    return any(term.lower() in low for term in ignore_terms)


def _apply_alias(label: str, alias_map: Dict[str, List[str]]) -> str:
    if not isinstance(alias_map, dict):
        return _normalize_whitespace(label)

    normalized = re.sub(r"[^a-z0-9 ]", " ", label.lower())
    normalized = _normalize_whitespace(normalized)
    for canonical, variants in alias_map.items():
        if not isinstance(variants, list):
            continue
        for variant in variants:
            normalized_variant = _normalize_whitespace(
                re.sub(r"[^a-z0-9 ]", " ", str(variant).lower())
            )
            if normalized_variant and normalized_variant in normalized:
                return canonical
    return _normalize_whitespace(label)


def _extract_account_id(full_text: str, filename: str) -> str:
    patterns = [
        r"account(?: number| #)?[:\s]+([A-Z]?\d{3,})",
        r"acct(?:ount)?[:#\s]+([A-Z]?\d{3,})",
    ]
    snippet = full_text[:8000]
    for pattern in patterns:
        match = re.search(pattern, snippet, flags=re.IGNORECASE)
        if match:
            return match.group(1)

    filename_digits = re.findall(r"\d{3,}", filename)
    if filename_digits:
        return filename_digits[-1]
    return filename


def _extract_relationship_parent_id(full_text: str) -> Optional[str]:
    match = re.search(
        r"(\d{3,})\s+is the Relationship Parent Account Number",
        full_text,
        flags=re.IGNORECASE,
    )
    return match.group(1) if match else None


def _extract_business_name(full_text: str) -> Optional[str]:
    stop_markers = (
        "STATEMENT DATE",
        "ACCOUNT:",
        "CONTACT:",
        "PHONE:",
        "SUBSIDIARY ACCOUNT ANALYSIS STATEMENT",
        "FAMILY PARENT ANALYSIS STATEMENT",
        "FOR THE PERIOD",
    )
    skip_markers = ("DEPOSITORY", "DEPOSITORY ACCOUNT")

    candidates: List[str] = []
    for raw in full_text.splitlines()[:80]:
        line = _normalize_whitespace(raw)
        if not line:
            continue

        upper = line.upper()
        if any(marker in upper for marker in stop_markers):
            break
        if any(marker in upper for marker in skip_markers):
            continue
        if re.search(r"\d", line):
            continue
        if not ALPHA_TOKEN.search(line):
            continue

        candidates.append(line)
        if len(candidates) >= 3:
            break

    if not candidates:
        return None
    return _normalize_whitespace(" ".join(candidates))


def _calculate_period_days(period_start: Optional[str], period_end: Optional[str]) -> Optional[int]:
    if not period_start or not period_end:
        return None
    try:
        start_dt = datetime.strptime(period_start, "%m/%d/%y")
        end_dt = datetime.strptime(period_end, "%m/%d/%y")
        return (end_dt - start_dt).days + 1
    except Exception:
        return None


def _extract_period(full_text: str) -> Dict[str, Optional[Any]]:
    match = PERIOD_PATTERN.search(full_text)
    if not match:
        return {"period_start": None, "period_end": None, "period_days": None}

    start_raw = match.group(1)
    end_raw = match.group(2)
    return {
        "period_start": start_raw,
        "period_end": end_raw,
        "period_days": _calculate_period_days(start_raw, end_raw),
    }


def _find_section(
    records: List[Dict[str, Any]], start_marker: str, end_markers: List[str]
) -> List[Dict[str, Any]]:
    start_idx: Optional[int] = None
    for i, rec in enumerate(records):
        if start_marker in rec["upper"]:
            start_idx = i
            break
    if start_idx is None:
        return []

    end_idx = len(records)
    for i in range(start_idx + 1, len(records)):
        upper = records[i]["upper"]
        if any(marker in upper for marker in end_markers):
            end_idx = i
            break
    return records[start_idx + 1 : end_idx]


def _find_account_history_section(records: List[Dict[str, Any]]) -> List[Dict[str, Any]]:
    section = _find_section(
        records,
        start_marker="ACCOUNT HISTORY",
        end_markers=[
            "SERVICE SUMMARY",
            "SUNWESTBANK.COM",
            "PAGE ",
        ],
    )
    if section:
        return section

    start_idx: Optional[int] = None
    for i in range(len(records) - 1):
        if records[i]["upper"] == "ACCOUNT" and records[i + 1]["upper"] == "HISTORY":
            start_idx = i + 1
            break
    if start_idx is None:
        return []

    end_idx = len(records)
    for i in range(start_idx + 1, len(records)):
        upper = records[i]["upper"]
        if any(
            marker in upper
            for marker in ["SERVICE SUMMARY", "SUNWESTBANK.COM", "PAGE "]
        ):
            end_idx = i
            break
    return records[start_idx + 1 : end_idx]


def _sanitize_label(label: str) -> str:
    cleaned = re.sub(r"\(.*?%\)", "", label)
    return _normalize_whitespace(cleaned).strip(":")


def _extract_amount_after_label(
    records: List[Dict[str, Any]], label_markers: List[str], lookahead: int = 6
) -> Optional[float]:
    upper_markers = [m.upper() for m in label_markers]
    for i, rec in enumerate(records):
        current = rec["upper"]
        if not any(marker in current for marker in upper_markers):
            continue
        for j in range(i + 1, min(i + 1 + lookahead, len(records))):
            token = records[j]["clean"]
            amount = _try_to_amount(token)
            if amount is not None:
                return amount
            if j > i + 1 and ALPHA_TOKEN.search(token):
                break
    return None


def _extract_rate_from_label(records: List[Dict[str, Any]], marker: str) -> Optional[float]:
    target = marker.upper()
    for rec in records:
        if target not in rec["upper"]:
            continue
        match = RATE_IN_LABEL.search(rec["clean"])
        if match:
            return float(match.group(1))
    return None


def _extract_reserve_rate(records: List[Dict[str, Any]]) -> Optional[float]:
    for rec in records:
        if "REQUIREMENT (" not in rec["upper"]:
            continue
        match = re.search(r"REQUIREMENT\s*\(\s*([0-9]+(?:\.[0-9]+)?)", rec["upper"])
        if match:
            return float(match.group(1))
    return None


def _extract_account_history_values(
    records: List[Dict[str, Any]]
) -> Optional[Dict[str, float]]:
    history = _find_account_history_section(records)
    if not history:
        return None

    for i, rec in enumerate(history):
        current_line = rec["clean"]
        if not ACCOUNT_HISTORY_PERIOD_PATTERN.fullmatch(current_line):
            inline_period = re.match(
                r"^\s*\d{2}/(?:\d{2}|\d{4})\s+", current_line
            )
            if not inline_period:
                continue
            inline_values = _history_amounts_from_line(
                current_line[inline_period.end() :]
            )
            if len(inline_values) >= 4:
                return {
                    "average_ledger_balance": inline_values[0],
                    "balance_supporting_services": inline_values[1],
                    "service_balance_required": inline_values[2],
                    "excess_deficit_balance": inline_values[3],
                }
            continue

        values: List[float] = []
        for next_rec in history[i + 1 :]:
            token = next_rec["clean"]
            if (
                token.upper() in {"YTD", "LAST 12"}
                or ACCOUNT_HISTORY_PERIOD_PATTERN.fullmatch(token)
            ):
                break
            line_amounts = _history_amounts_from_line(token)
            if not line_amounts:
                continue
            values.extend(line_amounts)
            if len(values) >= 4:
                return {
                    "average_ledger_balance": values[0],
                    "balance_supporting_services": values[1],
                    "service_balance_required": values[2],
                    "excess_deficit_balance": values[3],
                }

    return None


def _extract_account_history_service_balance_required(
    records: List[Dict[str, Any]]
) -> Optional[float]:
    values = _extract_account_history_values(records)
    return values.get("service_balance_required") if values else None


def _extract_labeled_service_balance_required(
    records: List[Dict[str, Any]]
) -> Optional[float]:
    labels = ["SERVICE BALANCE REQUIRED", "BALANCE REQUIRED"]
    for i, rec in enumerate(records):
        current = rec["upper"]
        split_label = (
            current == "REQUIRED"
            and i > 0
            and records[i - 1]["upper"] == "BALANCE"
            and (
                i < 2
                or records[i - 2]["upper"] in {"SERVICE", "SUPPORTING"}
                or records[i - 2]["upper"] not in {"EXCESS/", "EARNINGS"}
            )
        )
        if not any(label in current for label in labels) and not split_label:
            continue

        inline_tokens = rec["clean"].split()
        for token in reversed(inline_tokens):
            amount = _try_to_amount(token)
            if amount is not None:
                return amount

        for next_rec in records[i + 1 : min(i + 14, len(records))]:
            amount = _try_to_amount(next_rec["clean"])
            if amount is not None:
                return amount
            if (
                ALPHA_TOKEN.search(next_rec["clean"])
                and next_rec["upper"] not in {"SERVICE", "BALANCE", "REQUIRED"}
            ):
                break

    return None


def _parse_service_detail_rows(
    records: List[Dict[str, Any]], alias_config: Dict[str, Any]
) -> List[Dict[str, Any]]:
    aliases = alias_config.get("aliases", {})

    detail = _find_section(
        records,
        start_marker="SERVICE CHARGE DETAIL",
        end_markers=[
            "NET EARNINGS",
            "ACCOUNT HISTORY",
            "SERVICE SUMMARY",
            "SUNWESTBANK.COM",
            "PAGE ",
        ],
    )

    rows: List[Dict[str, Any]] = []
    current_category = "Account Services"

    i = 0
    while i < len(detail):
        rec = detail[i]
        line = rec["clean"]
        upper = rec["upper"]

        if upper in SERVICE_HEADERS or line.startswith("Subtotal"):
            i += 1
            continue

        if not ALPHA_TOKEN.search(line):
            i += 1
            continue

        # Some PDFs extract service rows as one inline record:
        # "<label> <volume> <unit price> <service charge>".
        # We first try to parse trailing numeric columns from the current line.
        source_label = line
        numeric_tokens: List[str] = []
        next_i = i + 1

        inline_parts = line.split()
        inline_numeric_reversed: List[str] = []
        while inline_parts and _is_numeric_token(inline_parts[-1]):
            inline_numeric_reversed.append(inline_parts.pop())

        inline_numeric_tokens = list(reversed(inline_numeric_reversed))
        inline_label = _normalize_whitespace(" ".join(inline_parts))
        if (
            inline_numeric_tokens
            and _try_to_amount(inline_numeric_tokens[-1]) is not None
            and inline_label
        ):
            source_label = inline_label
            numeric_tokens = inline_numeric_tokens
        else:
            label_parts: List[str] = [line]
            for j in range(i + 1, min(i + 10, len(detail))):
                lookahead_rec = detail[j]
                token = lookahead_rec["clean"]
                token_has_alpha = bool(ALPHA_TOKEN.search(token))

                if _is_numeric_token(token):
                    numeric_tokens.append(token)
                    next_i = j + 1
                    continue

                if token_has_alpha and not numeric_tokens:
                    if rec["indent"] <= 0 and lookahead_rec.get("indent", 0) > rec["indent"]:
                        # Category headers are commonly top-level lines followed by indented items.
                        next_i = i + 1
                        break
                    # Keep absorbing multi-line labels until numeric columns begin.
                    label_parts.append(token)
                    next_i = j + 1
                    continue

                if token_has_alpha:
                    next_i = j
                    break
                next_i = j + 1
            source_label = _normalize_whitespace(" ".join(label_parts))

        label = _sanitize_label(source_label)
        if len(label) < 2 or not ALPHA_TOKEN.search(label):
            i += 1
            continue

        charge = _try_to_amount(numeric_tokens[-1]) if numeric_tokens else None
        if charge is not None:
            volume_raw = ""
            unit_price_raw = ""
            has_volume = False
            has_unit_price = False

            if len(numeric_tokens) >= 3:
                volume_raw = numeric_tokens[0]
                unit_price_raw = numeric_tokens[1]
                has_volume = True
                has_unit_price = True
            elif len(numeric_tokens) == 2:
                # Some lines provide volume + charge with no explicit unit price.
                volume_raw = numeric_tokens[0]
                has_volume = True
            elif len(numeric_tokens) == 1:
                # Charge-only lines (for example, overdraft interest adjustments).
                pass

            canonical = _apply_alias(label, aliases)
            volume = _to_row_numeric(volume_raw) if has_volume and volume_raw else 0.0
            unit_price = _to_row_numeric(unit_price_raw) if has_unit_price and unit_price_raw else 0.0
            if volume is None:
                volume = 0.0
                volume_raw = ""
                has_volume = False
            if unit_price is None:
                unit_price = 0.0
                unit_price_raw = ""
                has_unit_price = False

            rows.append(
                {
                    "category": current_category,
                    "line_item": canonical,
                    "source_label": source_label,
                    "volume": volume,
                    "volume_raw": volume_raw,
                    "unit_price": unit_price,
                    "unit_price_raw": unit_price_raw,
                    "has_volume": has_volume,
                    "has_unit_price": has_unit_price,
                    "charge": round(charge, 2),
                }
            )
            i = next_i
            continue

        if rec["indent"] <= 0:
            current_category = _normalize_whitespace(line)

        i += 1

    return rows


def _service_rows_to_items(service_rows: List[Dict[str, Any]]) -> Dict[str, float]:
    items: Dict[str, float] = defaultdict(float)
    for row in service_rows:
        items[row["line_item"]] += float(row["charge"])
    return dict(sorted((k, round(v, 2)) for k, v in items.items()))


def _extract_statement_metrics(records: List[Dict[str, Any]]) -> Dict[str, Optional[float]]:
    net_section = _find_section(
        records,
        start_marker="NET EARNINGS",
        end_markers=[
            "BALANCE REQUIREMENTS",
            "ACCOUNT HISTORY",
            "SERVICE SUMMARY",
            "SUNWESTBANK.COM",
            "PAGE ",
        ],
    )
    balance_section = _find_section(
        records,
        start_marker="BALANCE REQUIREMENTS",
        end_markers=[
            "ACCOUNT HISTORY",
            "SERVICE SUMMARY",
            "SUNWESTBANK.COM",
            "PAGE ",
        ],
    )

    searchable_net = net_section if net_section else records
    searchable_balance = balance_section if balance_section else records
    service_summary_section = _find_section(
        records,
        start_marker="SERVICE SUMMARY",
        end_markers=[
            "ACCOUNT HISTORY",
            "SUNWESTBANK.COM",
            "PAGE ",
        ],
    )
    searchable_service_summary = service_summary_section if service_summary_section else records
    account_history_values = _extract_account_history_values(records) or {}

    metrics: Dict[str, Optional[float]] = {
        "credit_rate_percent": _extract_rate_from_label(searchable_net, "CURRENT PERIOD CREDIT"),
        "current_period_credit": _extract_amount_after_label(
            searchable_net, ["Current Period Credit"]
        ),
        "current_period_analyzed_charges": _extract_amount_after_label(
            searchable_net, ["Current Period Analyzed Charges", "Total Activity Charges"]
        ),
        "analyzed_charges_due_after_credit": _extract_amount_after_label(
            searchable_net, ["Analyzed Charges Due after Credit"]
        ),
        "fees_passed_to_parent": _extract_amount_after_label(
            searchable_net, ["Fees Passed to the Parent Account"]
        ),
        "total_fees_now_due": _extract_amount_after_label(
            searchable_net, ["Total Fees Now Due"]
        ),
        "average_daily_book_balance": _extract_amount_after_label(
            searchable_balance, ["Average Daily Book Balance"]
        ),
        "less_average_daily_float": _extract_amount_after_label(
            searchable_balance, ["Less Average Daily Float"]
        ),
        "average_daily_collected_balance": _extract_amount_after_label(
            searchable_balance, ["Average Daily Collected Balance"]
        ),
        "dda_balance_reserve": _extract_amount_after_label(
            searchable_balance, ["Less DDA Balance Reserve", "Requirement ("]
        ),
        "dda_reserve_percent": _extract_reserve_rate(searchable_balance),
        "balance_to_support_services": _extract_amount_after_label(
            searchable_balance, ["Balance to Support Services"]
        ),
        "labeled_service_balance_required": _extract_labeled_service_balance_required(records),
        "account_history_average_ledger_balance": account_history_values.get(
            "average_ledger_balance"
        ),
        "account_history_balance_supporting_services": account_history_values.get(
            "balance_supporting_services"
        ),
        "account_history_service_balance_required": account_history_values.get(
            "service_balance_required"
        ),
        "account_history_excess_deficit_balance": account_history_values.get(
            "excess_deficit_balance"
        ),
        "service_summary_total_activity_charges": _extract_amount_after_label(
            searchable_service_summary, ["Total Activity Charges"]
        ),
        "total_service_fee_savings_due_to_special": _extract_amount_after_label(
            searchable_service_summary, ["Total Service Fee Savings due to Special"]
        ),
    }

    if (
        metrics["fees_passed_to_parent"] is None
        and metrics["analyzed_charges_due_after_credit"] is not None
    ):
        metrics["fees_passed_to_parent"] = metrics["analyzed_charges_due_after_credit"]

    return metrics


def _round_optional(value: Optional[float]) -> Optional[float]:
    if value is None:
        return None
    return round(float(value), 2)


def parse_statement(
    filename: str, pdf_bytes: bytes, alias_config: Dict[str, Any]
) -> Dict[str, Any]:
    text = _extract_text(pdf_bytes)
    records = _line_records(text)
    metrics = _extract_statement_metrics(records)
    account_id = _extract_account_id(text, filename)
    service_rows = _parse_service_detail_rows(records, alias_config)
    items = _service_rows_to_items(service_rows)
    service_detail_total = round(sum(items.values()), 2)
    period = _extract_period(text)

    statement_type = (
        "parent" if "FAMILY PARENT ANALYSIS STATEMENT" in text.upper() else "subsidiary"
    )
    reconciliation_delta = 0.0
    metric_analyzed_charges = metrics.get("current_period_analyzed_charges")
    if metric_analyzed_charges is not None:
        reconciliation_delta = round(float(metric_analyzed_charges) - service_detail_total, 2)
        if abs(reconciliation_delta) >= 0.01:
            adjustment_label = "Statement Reconciliation Adjustment"
            service_rows.append(
                {
                    "category": "Service Charge Detail",
                    "line_item": adjustment_label,
                    "source_label": (
                        "Auto reconciliation to statement Current Period Analyzed Charges"
                    ),
                    "volume": 0.0,
                    "volume_raw": "",
                    "unit_price": 0.0,
                    "unit_price_raw": "",
                    "has_volume": False,
                    "has_unit_price": False,
                    "charge": round(reconciliation_delta, 2),
                }
            )
            items = _service_rows_to_items(service_rows)
            service_detail_total = round(sum(items.values()), 2)

    analyzed_charges = metrics.get("current_period_analyzed_charges")
    if analyzed_charges is None:
        analyzed_charges = service_detail_total

    earnings_credit = metrics.get("current_period_credit")
    if earnings_credit is None:
        earnings_credit = 0.0

    due_after_credit = metrics.get("analyzed_charges_due_after_credit")
    if due_after_credit is None:
        due_after_credit = max(float(analyzed_charges) - float(earnings_credit), 0.0)

    fees_passed = metrics.get("fees_passed_to_parent")
    if fees_passed is None and statement_type == "subsidiary":
        fees_passed = due_after_credit
    labeled_service_balance_required = metrics.get("labeled_service_balance_required")
    account_history_service_balance_required = metrics.get(
        "account_history_service_balance_required"
    )
    service_balance_required = (
        labeled_service_balance_required
        if labeled_service_balance_required is not None
        else account_history_service_balance_required
        if account_history_service_balance_required is not None
        else None
    )
    service_balance_required_source = (
        "labeled"
        if labeled_service_balance_required is not None
        else "account_history"
        if account_history_service_balance_required is not None
        else "missing"
    )

    return {
        "filename": filename,
        "account_id": account_id,
        "business_name": _extract_business_name(text),
        "relationship_parent_account_id": _extract_relationship_parent_id(text),
        "statement_type": statement_type,
        "period_start": period["period_start"],
        "period_end": period["period_end"],
        "period_days": period["period_days"],
        "items": items,
        "service_rows": service_rows,
        "statement_total": service_detail_total,
        "service_detail_total": service_detail_total,
        "service_detail_reconciliation_delta": round(reconciliation_delta, 2),
        "metrics": {k: _round_optional(v) for k, v in metrics.items()},
        "analyzed_charges": round(float(analyzed_charges), 2),
        "earnings_credit": round(float(earnings_credit), 2),
        "analyzed_charges_due_after_credit": round(float(due_after_credit), 2),
        "fees_passed_to_parent": _round_optional(fees_passed),
        "average_daily_book_balance": _round_optional(metrics.get("average_daily_book_balance")),
        "average_daily_collected_balance": _round_optional(
            metrics.get("average_daily_collected_balance")
        ),
        "less_average_daily_float": _round_optional(metrics.get("less_average_daily_float")),
        "service_balance_required": service_balance_required,
        "service_balance_required_source": service_balance_required_source,
        "account_history_average_ledger_balance": metrics.get(
            "account_history_average_ledger_balance"
        ),
        "account_history_balance_supporting_services": metrics.get(
            "account_history_balance_supporting_services"
        ),
        "account_history_excess_deficit_balance": metrics.get(
            "account_history_excess_deficit_balance"
        ),
    }


def _format_volume(value: float) -> str:
    if abs(value - round(value)) < 0.0001:
        return f"{int(round(value)):,}"
    return f"{value:,.3f}".rstrip("0").rstrip(".")


def _format_price(value: float) -> str:
    return f"{value:,.4f}"


def _format_money(value: float) -> str:
    return f"${value:,.2f}"


def _aggregate_service_rows(parsed_accounts: List[Dict[str, Any]]) -> List[Dict[str, Any]]:
    grouped: Dict[str, Dict[str, Any]] = {}
    order: List[str] = []

    for account in parsed_accounts:
        for row in account.get("service_rows", []):
            key = row["line_item"]
            if key not in grouped:
                grouped[key] = {
                    "category": row["category"],
                    "line_item": row["line_item"],
                    "volume": 0.0,
                    "unit_price": row["unit_price"],
                    "has_volume": False,
                    "has_unit_price": False,
                    "charge": 0.0,
                }
                order.append(key)
            grouped[key]["volume"] += float(row["volume"])
            grouped[key]["charge"] += float(row["charge"])
            grouped[key]["has_volume"] = grouped[key]["has_volume"] or bool(
                row.get("has_volume")
            )
            grouped[key]["has_unit_price"] = grouped[key]["has_unit_price"] or bool(
                row.get("has_unit_price")
            )
            if grouped[key]["unit_price"] == 0 and row["unit_price"] > 0:
                grouped[key]["unit_price"] = row["unit_price"]

    grouped_rows: List[Dict[str, Any]] = []
    category_order: List[str] = []
    for key in order:
        row = grouped[key]
        entry = {
            "category": row["category"],
            "line_item": row["line_item"],
            "volume": float(row["volume"]),
            "volume_display": _format_volume(float(row["volume"]))
            if row.get("has_volume")
            else "",
            "unit_price": float(row["unit_price"]),
            "unit_price_display": _format_price(float(row["unit_price"]))
            if row.get("has_unit_price")
            else "",
            "has_volume": bool(row.get("has_volume")),
            "has_unit_price": bool(row.get("has_unit_price")),
            "charge": float(row["charge"]),
        }
        grouped_rows.append(entry)
        if entry["category"] not in category_order:
            category_order.append(entry["category"])

    groups: List[Dict[str, Any]] = []
    for category in category_order:
        rows = [r for r in grouped_rows if r["category"] == category]
        subtotal = math.fsum(float(r["charge"]) for r in rows)
        groups.append({"category": category, "rows": rows, "subtotal": subtotal})

    return groups


def analyze_statements(
    statements: List[Tuple[str, bytes]],
    alias_config: Dict[str, Any],
    relationship_credit_rate_percent: float = 0.25,
    relationship_reserve_percent: float = 10.0,
) -> Dict[str, Any]:
    parsed = [parse_statement(name, data, alias_config) for name, data in statements]
    parsed.sort(key=lambda p: str(p["account_id"]))

    rollup: Dict[str, float] = defaultdict(float)
    for entry in parsed:
        for item, amount in entry["items"].items():
            rollup[item] += amount

    sorted_rollup = dict(sorted((k, math.fsum([v])) for k, v in rollup.items()))
    grand_total = math.fsum(sorted_rollup.values())

    total_book = math.fsum(
        float(a.get("average_daily_book_balance") or 0.0) for a in parsed
    )
    total_float = math.fsum(
        float(a.get("less_average_daily_float") or 0.0) for a in parsed
    )
    total_collected = math.fsum(
        float(a.get("average_daily_collected_balance") or 0.0) for a in parsed
    )
    relationship_rows: List[Dict[str, Any]] = []
    total_earnings_credit_sub_cents = 0
    total_analyzed_charges_sub = 0.0
    total_fees_passed = 0.0
    total_service_fee_savings_due_to_special = 0.0

    for entry in parsed:
        analyzed = float(entry.get("analyzed_charges") or 0.0)
        credit = float(entry.get("earnings_credit") or 0.0)
        passed = entry.get("fees_passed_to_parent")
        if passed is None:
            passed = max(analyzed - credit, 0.0)
        passed = float(passed)
        ledger = float(entry.get("average_daily_book_balance") or 0.0)
        available = float(entry.get("average_daily_collected_balance") or 0.0)

        relationship_rows.append(
            {
                "account_id": entry["account_id"],
                "average_ledger_balance": ledger,
                "average_available_balance": available,
                "earned_credit": credit,
                "activity_charge": analyzed,
                "analysis_position": passed,
                "tooltip_average_ledger_balance": (
                    f"Account {entry['account_id']} Average Daily Book Balance "
                    f"from statement = {_format_money(ledger)}"
                ),
                "tooltip_average_available_balance": (
                    f"Account {entry['account_id']} Average Daily Collected Balance "
                    f"from statement = {_format_money(available)}"
                ),
                "tooltip_earned_credit": (
                    f"Account {entry['account_id']} Current Period Credit "
                    f"from statement = {_format_money(credit)}"
                ),
                "tooltip_activity_charge": (
                    f"Account {entry['account_id']} Current Period Analyzed Charges "
                    f"from statement = {_format_money(analyzed)}"
                ),
                "tooltip_analysis_position": (
                    f"Account {entry['account_id']} Fees Passed to Parent "
                    f"(or due after credit) = {_format_money(passed)}"
                ),
            }
        )
        total_earnings_credit_sub_cents += _to_cents(entry.get("earnings_credit"))
        total_analyzed_charges_sub += analyzed
        total_fees_passed += passed
        total_service_fee_savings_due_to_special += float(
            entry.get("metrics", {}).get("total_service_fee_savings_due_to_special") or 0.0
        )

    total_earnings_credit_sub = total_earnings_credit_sub_cents / 100.0

    relationship_rows.sort(key=lambda r: str(r["account_id"]))
    activity_charge_total = math.fsum(
        float(row.get("activity_charge") or 0.0) for row in relationship_rows
    )
    business_name = next(
        (
            _normalize_whitespace(str(a.get("business_name") or ""))
            for a in parsed
            if _normalize_whitespace(str(a.get("business_name") or ""))
        ),
        "",
    )

    period_start = next((a.get("period_start") for a in parsed if a.get("period_start")), None)
    period_end = next((a.get("period_end") for a in parsed if a.get("period_end")), None)
    period_days = (
        _calculate_period_days(period_start, period_end)
        or next((a.get("period_days") for a in parsed if a.get("period_days")), None)
        or 30
    )
    for entry in parsed:
        parsed_required = entry.get("service_balance_required")
        if parsed_required is not None:
            entry["service_balance_required_rollup_value"] = float(parsed_required)
            entry["service_balance_required_rollup_source"] = entry.get(
                "service_balance_required_source", "parsed"
            )
            continue

        entry["service_balance_required_rollup_value"] = 0.0
        entry["service_balance_required_rollup_source"] = "missing"

    missing_service_balance_required = [
        str(entry.get("account_id") or entry.get("filename") or "unknown")
        for entry in parsed
        if entry.get("service_balance_required") is None
    ]
    if missing_service_balance_required:
        raise ValueError(
            "Missing parsed Service Balance Required / Balance Required value for "
            "account(s): "
            + ", ".join(missing_service_balance_required)
            + ". This field is only the sum of parsed subsidiary values; no DDA, "
            "ECR, or Account History whole-dollar calculation is used."
        )

    total_service_balance_required = math.fsum(
        float(a.get("service_balance_required_rollup_value") or 0.0) for a in parsed
    )
    parent_acct = next(
        (a.get("relationship_parent_account_id") for a in parsed if a.get("relationship_parent_account_id")),
        None,
    )
    statement_month = "MM/YY"
    if period_end and re.fullmatch(r"\d{2}/\d{2}/\d{2}", str(period_end)):
        statement_month = f"{str(period_end)[:2]}/{str(period_end)[-2:]}"

    dda_reserve = total_collected * (relationship_reserve_percent / 100.0)
    balance_to_support = total_collected - dda_reserve
    relationship_credit = total_earnings_credit_sub
    service_detail_groups = _aggregate_service_rows(parsed)
    service_detail_total = math.fsum(float(g["subtotal"]) for g in service_detail_groups)
    deposit_assessment_row = next(
        (
            row
            for group in service_detail_groups
            for row in group.get("rows", [])
            if str(row.get("line_item", "")).lower()
            == "deposit assessment fee per $1000".lower()
        ),
        None,
    )
    relationship_analyzed_charges = activity_charge_total
    relationship_due_after_credit = total_fees_passed
    activity_charge_difference = relationship_analyzed_charges - activity_charge_total

    line_item_breakdowns: Dict[str, str] = {}
    for item, total in sorted_rollup.items():
        components: List[str] = []
        for entry in parsed:
            value = float(entry.get("items", {}).get(item, 0.0))
            if abs(value) > 0.00001:
                components.append(f'{entry["account_id"]}: {_format_money(value)}')
        if components:
            line_item_breakdowns[item] = (
                " + ".join(components) + f" = {_format_money(float(total))}"
            )
        else:
            line_item_breakdowns[item] = f"Total = {_format_money(float(total))}"

    service_detail_tooltips: Dict[str, str] = {}
    for group in service_detail_groups:
        for row in group["rows"]:
            label = row["line_item"]
            components: List[str] = []
            for entry in parsed:
                matching = [
                    r
                    for r in entry.get("service_rows", [])
                    if r.get("line_item") == label
                ]
                if not matching:
                    continue
                account_charge = math.fsum(float(r.get("charge", 0.0)) for r in matching)
                if abs(account_charge) < 0.00001:
                    continue
                components.append(f'{entry["account_id"]}: {_format_money(account_charge)}')
            suffix = f"Total = {_format_money(float(row['charge']))}"
            if label.lower() == "deposit assessment fee per $1000".lower():
                suffix = (
                    f"Summed from uploaded statement rows as "
                    f"{_format_volume(float(row['volume']))} × {row['unit_price_display']} "
                    f"= {_format_money(float(row['charge']))}"
                )
            service_detail_tooltips[label] = (
                (" + ".join(components) + " | " if components else "") + suffix
            )

    summary_tooltips = {
        "total_activity_charges": (
            "Sum of service charge detail subtotals = "
            + _format_money(service_detail_total)
        ),
        "total_service_fee_savings_due_to_special": (
            "Summed from each subsidiary SERVICE SUMMARY 'Total Service Fee Savings due to Special' = "
            + _format_money(round(total_service_fee_savings_due_to_special, 2))
        ),
        "total_fees_passed_to_parent": (
            "Sum of account analysis positions passed up: "
            + " + ".join(
                [
                    f"{row['account_id']} {_format_money(float(row['analysis_position']))}"
                    for row in relationship_rows
                ]
            )
            + " = "
            + _format_money(round(total_fees_passed, 2))
        ),
        "current_period_credit": (
            "Sum of Relationship Account Summary Earned Credit column = "
            + " + ".join(
                [
                    f"{row['account_id']} {_format_money(float(row['earned_credit']))}"
                    for row in relationship_rows
                ]
            )
            + " = "
            + _format_money(relationship_credit)
        ),
        "current_period_analyzed_charges": (
            "Sum of Relationship Account Summary Activity Charge column = "
            + " + ".join(
                [
                    f"{row['account_id']} {_format_money(float(row['activity_charge']))}"
                    for row in relationship_rows
                ]
            )
            + " = "
            + _format_money(relationship_analyzed_charges)
        ),
        "analyzed_charges_due_after_credit": (
            "Sum of Relationship Account Summary Analysis Position column = "
            + " + ".join(
                [
                    f"{row['account_id']} {_format_money(float(row['analysis_position']))}"
                    for row in relationship_rows
                ]
            )
            + " = "
            + _format_money(relationship_due_after_credit)
        ),
        "dda_balance_reserve": (
            f"Average Daily Collected Balance {_format_money(total_collected)} × "
            f"{relationship_reserve_percent:.4f}% = {_format_money(dda_reserve)}"
        ),
        "service_balance_required": (
            "Sum of subsidiary Service Balance Required roll-up values = "
            + " + ".join(
                [
                    f"{entry['account_id']} "
                    f"{_format_money(float(entry.get('service_balance_required_rollup_value') or 0.0))}"
                    f" ({entry.get('service_balance_required_rollup_source', 'parsed')})"
                    for entry in parsed
                ]
            )
            + " = "
            + _format_money(total_service_balance_required)
        ),
    }

    account_history_average_ledger = total_book
    account_history_balance_supporting = balance_to_support
    account_history_service_required = total_service_balance_required
    # Keep account-level deficit behavior: sum each subsidiary Account History
    # Excess/Deficit Balance value (or a per-account fallback when missing).
    account_history_excess_deficit = math.fsum(
        float(
            a.get("account_history_excess_deficit_balance")
            if a.get("account_history_excess_deficit_balance") is not None
            else (
                float(
                    a.get("account_history_average_ledger_balance")
                    if a.get("account_history_average_ledger_balance") is not None
                    else a.get("average_daily_book_balance") or 0.0
                )
                - float(a.get("service_balance_required") or 0.0)
            )
        )
        for a in parsed
    )

    relationship_statement = {
        "business_name": business_name,
        "parent_account_id": parent_acct,
        "period_start": period_start,
        "period_end": period_end,
        "period_days": period_days,
        "statement_month": statement_month,
        "relationship_credit_rate_percent": round(float(relationship_credit_rate_percent), 4),
        "relationship_reserve_percent": round(float(relationship_reserve_percent), 4),
        "balance_requirements": {
            "average_daily_book_balance": total_book,
            "less_average_daily_float": total_float,
            "average_daily_collected_balance": total_collected,
            "dda_balance_reserve": dda_reserve,
            "balance_to_support_services": balance_to_support,
            "service_balance_required": total_service_balance_required,
        },
        "account_history_totals": {
            "average_ledger_balance": account_history_average_ledger,
            "balance_supporting_services": account_history_balance_supporting,
            "service_balance_required": account_history_service_required,
            "excess_deficit_balance": account_history_excess_deficit,
        },
        "net_earnings": {
            "current_period_credit": relationship_credit,
            "current_period_analyzed_charges": relationship_analyzed_charges,
            "analyzed_charges_due_after_credit": relationship_due_after_credit,
            "total_fees_now_due": relationship_due_after_credit,
        },
        "account_summary_rows": relationship_rows,
        "service_detail_groups": service_detail_groups,
        "service_detail_total_activity_charges": service_detail_total,
        "service_summary_total_service_fee_savings_due_to_special": total_service_fee_savings_due_to_special,
        "total_fees_passed_to_parent": total_fees_passed,
        "total_subsidiary_analyzed_charges": total_analyzed_charges_sub,
        "total_subsidiary_earned_credit": total_earnings_credit_sub,
        "math_checks": {
            "activity_charge_column_total": activity_charge_total,
            "net_earnings_analyzed_charges": relationship_analyzed_charges,
            "activity_charge_difference": activity_charge_difference,
            "analysis_position_column_total": total_fees_passed,
            "net_earnings_due_after_credit": relationship_due_after_credit,
            "due_after_credit_difference": relationship_due_after_credit - total_fees_passed,
            "service_balance_required_parsed_total": total_service_balance_required,
            "service_balance_required_account_history_display_total": math.fsum(
                float(a.get("service_balance_required") or 0.0) for a in parsed
            ),
            "service_detail_total_activity_charges": service_detail_total,
            "service_detail_vs_activity_charge_difference": service_detail_total
            - activity_charge_total,
            "deposit_assessment_volume": float(deposit_assessment_row.get("volume", 0.0))
            if deposit_assessment_row
            else 0.0,
            "deposit_assessment_charge": float(deposit_assessment_row.get("charge", 0.0))
            if deposit_assessment_row
            else 0.0,
            "deposit_assessment_volume_times_rate": (
                float(deposit_assessment_row.get("volume", 0.0))
                * float(deposit_assessment_row.get("unit_price", 0.0))
            )
            if deposit_assessment_row
            else 0.0,
            "deposit_assessment_charge_difference": (
                float(deposit_assessment_row.get("charge", 0.0))
                - (
                    float(deposit_assessment_row.get("volume", 0.0))
                    * float(deposit_assessment_row.get("unit_price", 0.0))
                )
            )
            if deposit_assessment_row
            else 0.0,
        },
        "line_item_breakdowns": line_item_breakdowns,
        "service_detail_tooltips": service_detail_tooltips,
        "summary_tooltips": summary_tooltips,
    }

    return {
        "accounts": parsed,
        "rollup": sorted_rollup,
        "grand_total": grand_total,
        "account_count": len(parsed),
        "relationship_rows": relationship_rows,
        "relationship_totals": {
            "total_average_daily_book_balance": total_book,
            "total_average_daily_collected_balance": total_collected,
            "total_earnings_credit": total_earnings_credit_sub,
            "total_analyzed_charges": total_analyzed_charges_sub,
            "total_fees_passed_to_parent": total_fees_passed,
            "relationship_current_period_credit": relationship_credit,
            "relationship_analyzed_charges": relationship_analyzed_charges,
            "relationship_fees_due_after_credit": relationship_due_after_credit,
        },
        "relationship_statement": relationship_statement,
    }


def _csv_amount(value: Any) -> str:
    try:
        return f"{float(value):.2f}"
    except Exception:
        return "0.00"


def to_csv(result_or_rollup: Any) -> str:
    buffer = io.StringIO()
    writer = csv.writer(buffer)

    # Backward compatibility: accept either full analyze_statements result
    # or legacy plain rollup dict.
    if isinstance(result_or_rollup, dict) and "rollup" not in result_or_rollup:
        writer.writerow(["Line Item", "Amount"])
        for key, value in sorted(result_or_rollup.items()):
            writer.writerow([key, _csv_amount(value)])
        return buffer.getvalue()

    result = result_or_rollup if isinstance(result_or_rollup, dict) else {}
    rollup = result.get("rollup", {})
    relationship = result.get("relationship_statement", {})
    summary_tooltips = relationship.get("summary_tooltips", {})
    balances = relationship.get("balance_requirements", {})
    earnings = relationship.get("net_earnings", {})

    accounts = result.get("accounts", [])
    account_order = [str(a.get("account_id", "")) for a in accounts]
    account_order = [a for a in account_order if a]

    writer.writerow(["Line Item Audit (Human Verification)"])
    line_item_header = [
        "Line Item",
        "Total",
        "Component Sum",
        "Difference",
        "Status",
    ] + [f"Acct {acct_id}" for acct_id in account_order] + ["Math"]
    writer.writerow(line_item_header)

    for key, value in sorted(rollup.items()):
        total = round(float(value or 0.0), 2)
        component_values: List[float] = []
        component_terms: List[str] = []
        account_cells: List[str] = []

        for account in accounts:
            acct_id = str(account.get("account_id", ""))
            acct_amount = round(float(account.get("items", {}).get(key, 0.0) or 0.0), 2)
            component_values.append(acct_amount)
            account_cells.append(_csv_amount(acct_amount) if abs(acct_amount) >= 0.005 else "")
            if abs(acct_amount) >= 0.005:
                component_terms.append(f"{acct_id} {_format_money(acct_amount)}")

        component_sum = round(sum(component_values), 2)
        difference = round(total - component_sum, 2)
        status = "OK" if abs(difference) < 0.01 else "CHECK"
        math_text = (
            (" + ".join(component_terms) + " = " + _format_money(component_sum))
            if component_terms
            else f"0.00 = {_format_money(component_sum)}"
        )

        writer.writerow(
            [
                key,
                _csv_amount(total),
                _csv_amount(component_sum),
                _csv_amount(difference),
                status,
                *account_cells,
                math_text,
            ]
        )

    writer.writerow([])

    balance_to_support = float(balances.get("balance_to_support_services") or 0.0)
    service_balance_required = float(balances.get("service_balance_required") or 0.0)
    collected = float(balances.get("average_daily_collected_balance") or 0.0)
    dda_reserve = float(balances.get("dda_balance_reserve") or 0.0)
    due_after_credit = float(earnings.get("analyzed_charges_due_after_credit") or 0.0)

    writer.writerow(["Relationship Statement Math"])
    writer.writerow(["Metric", "Value", "Formula"])

    relationship_rows = [
        (
            "Average Daily Book Balance",
            balances.get("average_daily_book_balance", 0.0),
            "Sum of subsidiary Average Daily Book Balance values.",
        ),
        (
            "Less Average Daily Float",
            balances.get("less_average_daily_float", 0.0),
            "Sum of subsidiary Less Average Daily Float values.",
        ),
        (
            "Average Daily Collected Balance",
            balances.get("average_daily_collected_balance", 0.0),
            "Sum of subsidiary Average Daily Collected Balance values.",
        ),
        (
            "Less DDA Balance Reserve",
            balances.get("dda_balance_reserve", 0.0),
            summary_tooltips.get("dda_balance_reserve", ""),
        ),
        (
            "Balance to Support Services",
            balances.get("balance_to_support_services", 0.0),
            (
                f"{_format_money(collected)} - {_format_money(dda_reserve)} = "
                f"{_format_money(balance_to_support)}"
            ),
        ),
        (
            "Service Balance Required",
            balances.get("service_balance_required", 0.0),
            summary_tooltips.get(
                "service_balance_required",
                f"Sum of parsed subsidiary values = {_format_money(service_balance_required)}",
            ),
        ),
        (
            "Current Period Credit",
            earnings.get("current_period_credit", 0.0),
            summary_tooltips.get("current_period_credit", ""),
        ),
        (
            "Current Period Analyzed Charges",
            earnings.get("current_period_analyzed_charges", 0.0),
            summary_tooltips.get("current_period_analyzed_charges", ""),
        ),
        (
            "Analyzed Charges Due after Credit",
            earnings.get("analyzed_charges_due_after_credit", 0.0),
            summary_tooltips.get("analyzed_charges_due_after_credit", ""),
        ),
        (
            "Total Fees Now Due",
            earnings.get("total_fees_now_due", 0.0),
            (
                f"Matches Analyzed Charges Due after Credit = "
                f"{_format_money(due_after_credit)}"
            ),
        ),
        (
            "Total Service Fee Savings due to Special",
            relationship.get("service_summary_total_service_fee_savings_due_to_special", 0.0),
            summary_tooltips.get("total_service_fee_savings_due_to_special", ""),
        ),
    ]

    for metric, amount, math_text in relationship_rows:
        writer.writerow([metric, _csv_amount(amount), math_text])

    writer.writerow([])

    writer.writerow(["Subsidiary Account Inputs"])
    writer.writerow(
        [
            "Account",
            "Current Period Analyzed Charges",
            "Current Period Credit",
            "Fees Passed To Parent",
            "Service Detail Charges",
        ]
    )
    for account in accounts:
        acct_id = str(account.get("account_id", ""))
        writer.writerow(
            [
                acct_id,
                _csv_amount(account.get("analyzed_charges", 0.0)),
                _csv_amount(account.get("earnings_credit", 0.0)),
                _csv_amount(account.get("fees_passed_to_parent", 0.0) or 0.0),
                _csv_amount(account.get("service_detail_total", 0.0)),
            ]
        )

    return buffer.getvalue()
