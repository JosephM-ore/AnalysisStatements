# Rollup Engine Breakdown

Input:

List<Statement>

---

Step 1

Sort Accounts

---

Step 2

Aggregate Service Charges

Creates:

Rollup Dictionary

---

Step 3

Aggregate Balances

Book Balance

Collected Balance

Float

---

Step 4

Aggregate Credits

Relationship Credit

---

Step 5

Aggregate Charges

Relationship Charges

---

Step 6

Calculate DDA Reserve

Collected Balance × Reserve %

---

Step 7

Calculate Balance To Support Services

Collected Balance − Reserve

---

Step 8

Calculate Service Balance Required

Sum of subsidiary values

---

Step 9

Create Relationship Rows

One row per account

---

Step 10

Create Relationship Statement

Final report object