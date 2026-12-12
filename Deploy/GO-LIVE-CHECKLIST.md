# Pacsports Payroll — Go-Live Checklist

Setup: 3–4 PCs (Windows 10 and 11), SERVER = SQL Server 2008 R2 Standard (RTM 10.50.1600), you install each PC yourself.
Tick each box as you go. **Never skip the backup (C1).**

---

## A. Your dev PC (one time)

- [ ] **A1. .NET SDK 10 or newer.** Visual Studio 2026 includes it (SDK 11.x is fine — it builds `net10.0-windows`).
      Check: `"C:\Program Files\dotnet\dotnet.exe" --list-sdks` shows a `10.x` or newer line.
- [ ] **A2. DevExpress 26.1.3** still installed/licensed on this PC (needed to build, not on the user PCs).
- [ ] **A3. Inno Setup 7** (or 6.3+) — https://jrsoftware.org/isinfo.php
- [ ] **A4. First build after the net10 switch:** in VS → *Build > Clean Solution*, close VS, delete `bin` and `obj` in **Payroll** and **Payroll.Tests**, reopen, *Rebuild*.
- [ ] **A5. Test Explorer > Run All → all green (0 failed).**
- [ ] **A6. Smoke test (F5):** Login → Employees → Payroll Input → Compute a test cutoff → Payslip preview → Export Excel.
      Check the log (`%LOCALAPPDATA%\PayrollApp\Logs\payroll-YYYYMMDD.log`): it must contain `App started. Version 1.20.0.0 (.NET 10.x)`.

## B. Build the installer

- [ ] **B0.** Raise `<VersionPrefix>` in `Payroll\Payroll.vbproj` for every new release (now: `1.20.0`).
- [ ] **B1.** Double-click `Deploy\build-release.cmd` → it runs the tests, publishes to `publish\win-x64`, then builds the installer.
      Output: `Deploy\Output\PayrollApp_Setup_1.20.0.0.exe` (roughly 150–250 MB — includes the .NET runtime and DevExpress; *size is an estimate*).
      Do **not** compile `PayrollApp.iss` directly unless `publish\win-x64\Payroll.exe` already exists.
- [ ] **B2.** Copy the Setup .exe to a USB drive or shared folder.

## C. SERVER database (do this BEFORE installing the app on the PCs)

In SSMS, connected to the SERVER, with **the Payroll database selected** in the dropdown.

- [ ] **C1. BACKUP:** run `SQL\2026-12-05_GoLive_Backup.sql` → copy the `.bak` file somewhere else (USB / another PC).
- [ ] **C2. Run `SQL\2026-12-05_GoLive_Preflight.sql`** → look at result #2. Run only the scripts marked `MISSING`, **in date order**:

  | # | Script | Notes |
  |---|--------|-------|
  | 0 | `000_Base_Schema.sql` | **New database only.** Not needed on a SERVER that already works |
  | 1 | `2026-10-20_PayrollResults.sql` | |
  | 2 | `2026-10-21_DaysWorked_To_Basic.sql` | data migration (optional if already done) |
  | 3 | `2026-11-06_Settings_DeleteCheck_Preflight.sql` | read-only (optional) |
  | 4 | `2026-11-11_Employee_Phase3_Files.sql` | |
  | 5 | `2026-11-12_Employee_Rehire.sql` | |
  | 6 | `2026-11-13_Employee_EndOfContract_Salary.sql` | |
  | 7 | `2026-11-23_Payroll_Post_Export.sql` | |
  | 8 | `2026-11-25_Loan_InterestDefaults.sql` | |
  | 9 | `2026-11-25_Loan_Offset.sql` | |
  | 10 | `2026-11-25_Loan_OpeningPaid_Check.sql` | read-only (optional) |
  | 11 | `2026-11-26_Payslip.sql` | |
  | 12 | `2026-11-27_Employee_Contract_MinimumWage.sql` | |
  | 13 | `2026-11-27_Employee_FixTransactions.sql` | |
  | 14 | `2026-11-28_Employee_JobClass_Optional.sql` | |
  | 15 | `2026-11-30_Create_payroll_app_Login.sql` | **required on SERVER** (the app's SQL login) |
  | 16 | `2026-11-30_Employee_Import_EmailOptional.sql` | |
  | 17 | `2026-12-01_SchemaVersion.sql` | |
  | 18 | `2026-12-02_AuditLog.sql` | |
  | 19 | `2026-12-03_EffectiveDated_Tables.sql` | |
  | 20 | `2026-12-04_PayCycle_Prorate.sql` | |
  | 21 | `2026-12-04_13thMonth_Payslip.sql` | 13th month payslip email log |
  | 22 | `2026-12-06_Reports_Register_Remittance.sql` | D12: Payroll Register / Remittance Summary permissions |
  | 23 | `2026-12-07_RetroPay.sql` | D13 |
  | 24 | `2026-12-10_Reports_WithholdingTax.sql` | D18 |
  | 25 | `2026-12-11_13thMonthPay.sql` | ← **the one the app checks for (RequiredSchemaScript, v1.20.0)** |
  | 26 | `2026-12-12_Dashboard.sql` | D19: "Dashboard - Payroll amounts" permission (optional, but recommended) |
  | 27 | `2026-12-05_GoLive_Preflight.sql` | read-only, run again at the end |

  **NEVER run on the SERVER:** `TEST_ONLY_*.sql`.
- [ ] **C3. Run Preflight again** → result #6 must say `READY`.

## D. Each PC (3–4 PCs)

- [ ] **D1.** Right-click the Setup → *Run as administrator* (or enter the admin password at the UAC prompt).
- [ ] **D2.** **Settings PIN page** (only appears if the PC has no PIN yet): enter the PIN. Use the same PIN on every PC so it is easy to remember — keep it somewhere safe.
- [ ] **D3.** On the last page, keep **"Open Database Settings now"** ticked → enter the SERVER, database, and `payroll_app` login → *Test* → *Save*.
- [ ] **D4.** Open the app as the real user (not admin) → it must go straight to Login, with no schema warning.
- [ ] **D5.** Log in, open Employees and one Posted cutoff. If you get a **"pre-login handshake"** or **"SSL/TLS"** error → see *Troubleshooting* below.
- [ ] **D6.** Write down: PC name / Windows 10 or 11 / OK or not.

> Upgrading in a later delivery: just run the new Setup on each PC. It will not ask for the PIN or DB settings again
> (they live in `C:\ProgramData\PayrollApp`, which the Setup never touches — not even on uninstall).
> **Always run the new SQL on the SERVER first, then install the new app on the PCs.**

## E. First-run setup in the app (once, on one PC)

- [ ] Company Profile, Agency Registration (SSS/PhilHealth/Pag-IBIG/TIN), Company Bank
- [ ] Users + Module Access (don't use the admin account day to day)
- [ ] General Settings, Pay Cycles (check **Prorate mid-cutoff**: ON for Basic Salary)
- [ ] Statutory tables + Withholding tax table — with the correct **EffectiveFrom** dates
- [ ] Minimum Wage rates + Wage Area of each branch
- [ ] Cutoffs (Generate Cutoff) for the parallel run and the go-live month
- [ ] Employees (import), Fix Transactions
- [ ] Loans (remaining balances as of Dec 1, 2026) — *Loans > Import*:
      1. **Backup first:** `SQL\D19.1_LoanImport_Reset_SQL\2026-12-12_Backup_Before_Loan_Import.sql`.
      2. Import on **LOCAL first**, then on the SERVER. After each: run `SQL\2026-12-12_Loan_Import_Check.sql` →
         118 loans / 63 employees / balance 3,330,732.54 / first payday 122,994.01.
      3. Mistake **before Post** → `SQL\D19.1_LoanImport_Reset_SQL\2026-12-12_Loan_Import_Reset.sql` (dry run first), fix the Excel, import again, re-process.
         **After Post** → no reset; correct it in the Loans module (Edit / Change deduction / Offset).
- [ ] 13th month — **still manual for 2026.** The app has it (D14) but **do NOT Post a 2026 release**, so nothing is paid twice.
- [ ] Users: give *Dashboard - Payroll amounts* (View) only to Accounting/Admin.

## F. Parallel run (C1Pay and PayrollApp side by side)

**Plan:** S1 Dec 2026 (pay **Dec 15**) = first parallel run — **C1Pay stays official** (its bank file is the one sent to BDO).
If S1 matches → S2 Dec 2026 = second parallel run (or go-live, if Accounting agrees). Otherwise go-live = first cutoff of January 2027.
**Check the Pay Date of each December cutoff before processing** (Settings > Payroll Settings > Cutoff): weekend → nearest Friday,
holiday → one day before the holiday. Example: S2 Dec — Dec 30 and Dec 31 are holidays → Dec 29, if the company follows that calendar.

For each parallel cutoff:
1. Same inputs in C1Pay and in PayrollApp (the same attendance/OT file).
2. Compute in the app (do not Post yet).
3. Compare each employee, column by column:

   | Column | Expected |
   |---|---|
   | Basic / Days worked / OT / Holiday / ND | **Same** |
   | Gross Pay | **Same** |
   | SSS / PhilHealth / Pag-IBIG | **Same** (if both use the same tables) |
   | Withholding Tax | **Different** — C1Pay's tax table is outdated. Write down the difference and why. |
   | Loans | **Same** per employee (after the Loan Import). Any difference → check the Excel row first |
   | Net Pay | Difference = tax difference only. **Any other cause is a bug — report it.** |

4. **How to prove the tax computation is right even though C1Pay's table is old:**
   restore the SERVER backup on LOCAL as a separate database (e.g. `PayrollDB_Parallel`),
   and there create a **new version** of the withholding tax table identical to C1Pay's
   (*New version*, EffectiveFrom ≤ the Pay Date of the test cutoff). Compute again there:
   it must now match C1Pay **exactly**. If it does, the difference on the SERVER comes from the table alone.
   **LOCAL copy only — never do this on the SERVER.**
5. After 2 cutoffs pass → go live. If not → C1Pay stays official; fix, then repeat.

## G. Backup plan (SERVER)

- [ ] **Daily full backup** using SQL Server Agent → *Maintenance Plan* (Standard edition has the Agent); keep 14 days.
- [ ] **Before posting a cutoff** and **before running any new SQL script**: run `2026-12-05_GoLive_Backup.sql`.
- [ ] Weekly: copy the latest `.bak` off the server (USB / another PC / company cloud).
- [ ] Monthly: test-restore a backup on LOCAL — a backup that has never been restored is not proven.
- [ ] Keep in a safe place: the Settings PIN, the `payroll_app` password, the app's admin account.
      (No need to back up `C:\ProgramData\PayrollApp` — it is faster to set up again with the Setup + PIN + DB Settings.)

## H. Troubleshooting

| Symptom | Likely cause | What to do |
|---|---|---|
| `publish\win-x64\Payroll.exe is missing` when compiling the .iss | The .iss was compiled before publishing, or publish went to a different folder | Run `Deploy\build-release.cmd` (it publishes to `publish\win-x64` before compiling) |
| "pre-login handshake" / "SSL Provider" error on one PC only | **Guess:** SQL 2008 R2 **RTM** only supports TLS 1.0; that PC's Windows may have TLS 1.0 turned off (more likely on newer Windows 11) | Send the full error from the log. The long-term fix is updating SQL Server 2008 R2 to SP3 + the TLS 1.2 update (needs IT/DBA approval) |
| Schema warning before Login | A SQL script is missing on the SERVER | Section C |
| "needs administrator rights" when saving DB settings | Normal — only an admin can do the first setup | `Payroll.exe --db-settings` from a Command Prompt (Run as administrator) |
| Forgot the PIN | — | `Payroll.exe --set-settings-pin <new PIN>` (Run as administrator) |
| Forgot the password / account locked | — | `Payroll.exe --reset-password <username> <new password>` |
| Upgrade fails ("file in use") | Payroll.exe is open under another Windows user | Have that user sign out or restart the PC, then run the Setup again |

`Payroll.exe` is in `C:\Program Files\PACSPORTS\Payroll\`.
