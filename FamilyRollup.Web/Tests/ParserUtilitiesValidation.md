# Parser Utilities Validation

NormalizeWhitespace

Input:
"  hello    world  "

Expected:
"hello world"

---

ToAmount

Input:
123.45

Expected:
123.45

---

Input:
(123.45)

Expected:
-123.45

---

Input:
123.45CR

Expected:
-123.45

---

Input:
123.45-

Expected:
-123.45

---

ToNumber

Input:
123

Expected:
123

---

Input:
123.456

Expected:
123.456

---

Input:
ABC

Expected:
Exception