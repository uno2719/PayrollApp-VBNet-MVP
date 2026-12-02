# Pacsports Payroll — Go-Live Checklist (Delivery 11)

Para sa: 3–4 PCs (Windows 10 at 11), SERVER = SQL Server 2008 R2 Standard (RTM 10.50.1600), ikaw ang nag-i-install bawat PC.
Lagyan ng ✔ habang ginagawa. **Huwag laktawan ang Backup (B1).**

---

## A. Sa dev PC mo (isang beses lang)

- [ ] **A1. Visual Studio 2026** (may .NET 10 SDK). *Hula batay sa Microsoft support matrix:* VS 2026 ang opisyal na para sa .NET 10; sa VS 2022 malamang hindi ito mag-build.
      I-check: `dotnet --list-sdks` → may `10.0.xxx`.
- [ ] **A2. DevExpress 26.1.3** naka-install/naka-license pa rin sa PC na ito (kailangan sa build, hindi sa mga user PC).
- [ ] **A3. Inno Setup 6.3 o mas bago** — https://jrsoftware.org/isinfo.php
- [ ] **A4. Unang build pagkatapos ng net10:** sa VS → *Build > Clean Solution*, isara ang VS, burahin ang `bin` at `obj` ng **Payroll** at **Payroll.Tests**, buksan ulit, *Rebuild*.
- [ ] **A5. Test Explorer > Run All → 57/57 green.**
- [ ] **A6. Smoke test (F5):** Login → Employees → Payroll Input → Compute ng isang test cutoff → Payslip preview → Export Excel. Tingnan ang log (`%LOCALAPPDATA%\PayrollApp\Logs\payroll-YYYYMMDD.log`): dapat may `App started. Version 1.11.0.0 (.NET 10.x)`.

## B. Gumawa ng installer

- [ ] **B0.** Itaas ang `<VersionPrefix>` sa `Payroll\Payroll.vbproj` kapag bagong release (ngayon: `1.11.0`).
- [ ] **B1.** I-double-click ang `Deploy\build-release.cmd` → test → publish → installer.
      Output: `Deploy\Output\PayrollApp_Setup_1.11.0.0.exe` (mga 150–250 MB — kasama na ang .NET runtime at DevExpress. *Hula ang laki.*)
- [ ] **B2.** Kopyahin ang Setup .exe sa USB o shared folder.

## C. SERVER database (gawin BAGO i-install ang app sa mga PC)

Sa SSMS, naka-connect sa SERVER, **naka-select ang Payroll database** sa dropdown.

- [ ] **C1. BACKUP:** patakbuhin ang `SQL\2026-12-05_GoLive_Backup.sql` → kopyahin ang `.bak` sa ibang lugar (USB / ibang PC).
- [ ] **C2. Patakbuhin ang `SQL\2026-12-05_GoLive_Preflight.sql`** → tingnan ang result #2. Ang may `MISSING` lang ang patakbuhin, **sunod-sunod ayon sa petsa**:

  | # | Script | Tandaan |
  |---|--------|---------|
  | 0 | `000_Base_Schema.sql` | **BAGONG database lang.** Hindi kailangan sa SERVER na gumagana na |
  | 1 | `2026-10-20_PayrollResults.sql` | |
  | 2 | `2026-10-21_DaysWorked_To_Basic.sql` | data migration (optional kung tapos na) |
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
  | 15 | `2026-11-30_Create_payroll_app_Login.sql` | **kailangan sa SERVER** (login ng app) |
  | 16 | `2026-11-30_Employee_Import_EmailOptional.sql` | |
  | 17 | `2026-12-01_SchemaVersion.sql` | |
  | 18 | `2026-12-02_AuditLog.sql` | |
  | 19 | `2026-12-03_EffectiveDated_Tables.sql` | |
  | 20 | `2026-12-04_PayCycle_Prorate.sql` | ← ito ang hinahanap ng app (RequiredSchemaScript) |
  | 21 | `2026-12-05_GoLive_Preflight.sql` | read-only, patakbuhin ulit sa dulo |

  **HUWAG patakbuhin sa SERVER:** `TEST_ONLY_*.sql`.
- [ ] **C3. Preflight ulit** → result #6 dapat `READY`.

## D. Bawat PC (3–4 PCs)

- [ ] **D1.** I-right-click ang Setup → *Run as administrator* (o i-type ang admin password sa UAC).
- [ ] **D2.** **Settings PIN page** (lalabas lang kung wala pang PIN sa PC): ilagay ang PIN. Iisang PIN sa lahat ng PC para madaling tandaan — itago sa ligtas na lugar.
- [ ] **D3.** Sa dulo, naka-check ang **"Open Database Settings now"** → ilagay ang SERVER, database, at `payroll_app` login → *Test* → *Save*.
- [ ] **D4.** Buksan ang app bilang ang tunay na user (hindi admin) → dapat diretso sa Login, walang schema warning.
- [ ] **D5.** Mag-login, buksan ang Employees at isang Posted cutoff. Kung **"pre-login handshake"** o **"SSL/TLS"** ang error → tingnan ang *Troubleshooting* sa ibaba.
- [ ] **D6.** Isulat: PC name / Windows 10 o 11 / OK ba.

> Upgrade sa susunod na delivery: patakbuhin lang ang bagong Setup sa bawat PC. Hindi na hihingi ng PIN o DB settings
> (nasa `C:\ProgramData\PayrollApp` — hindi ginagalaw ng Setup, kahit uninstall).
> **Laging SQL muna sa SERVER, bago ang bagong app sa PCs.**

## E. First-run setup sa app (isang beses, sa isang PC)

- [ ] Company Profile, Agency Registration (SSS/PhilHealth/Pag-IBIG/TIN), Company Bank
- [ ] Users + Module Access (huwag gamitin ang admin account sa araw-araw)
- [ ] General Settings, Pay Cycles (tingnan ang **Prorate mid-cutoff**: ON sa Basic Salary)
- [ ] Statutory tables + Withholding tax table — tama ang **EffectiveFrom** (D9)
- [ ] Minimum Wage rates + Wage Area ng branches
- [ ] Cutoffs (Generate Cutoff) para sa parallel run at sa go-live month
- [ ] Employees (import), Fix Transactions
- [ ] Loans — **hinihintay pa sa Accounting Head.** Hangga't wala, ang Net Pay ay HINDI magtutugma sa C1Pay (normal).
- [ ] 13th month — **manual pa rin ngayong 2026.** Huwag itong ilagay sa app ngayong taon para walang doble.

## F. Parallel run (C1Pay + PayrollApp nang sabay)

**Default na plano (palitan kung iba ang gusto mo):** 2 cutoffs ng Disyembre 2026 = parallel run;
**go-live = unang cutoff ng Enero 2027** (malinis ang simula ng taon para sa tax at 13th month ng 2027).

Bawat parallel cutoff:
1. Parehong input sa C1Pay at sa PayrollApp (iisang attendance/OT file).
2. Compute sa app (huwag munang i-Post).
3. I-compare bawat empleyado, column by column:

   | Column | Dapat |
   |---|---|
   | Basic / Days worked / OT / Holiday / ND | **Pareho** |
   | Gross Pay | **Pareho** |
   | SSS / PhilHealth / Pag-IBIG | **Pareho** (kung parehong table) |
   | Withholding Tax | **May diperensya** — luma ang tax table ng C1Pay. Isulat ang diperensya at dahilan. |
   | Loans | Wala pa sa app → huwag munang i-compare |
   | Net Pay | Diperensya = Tax diff + Loans lang. **Kapag may iba pang dahilan, bug iyon — i-report.** |

4. **Paraan para mapatunayang tama ang tax computation kahit luma ang table ng C1Pay:**
   i-restore ang backup ng SERVER sa LOCAL bilang hiwalay na database (hal. `PayrollDB_Parallel`),
   at doon gumawa ng **bagong version** ng withholding tax table na kapareho ng nasa C1Pay
   (*New version*, EffectiveFrom ≤ Pay Date ng test cutoff — D9). Compute ulit doon:
   dapat **eksaktong** pareho na sa C1Pay. Kapag ganoon, ang diperensya sa SERVER ay dahil lang sa table.
   **LOCAL copy lang ito — huwag gawin sa SERVER.**
5. Kapag 2 cutoffs na pasado → go-live. Kapag hindi → C1Pay pa rin ang opisyal, ayusin, ulitin.

## G. Backup plan (SERVER)

- [ ] **Araw-araw na full backup** gamit ang SQL Server Agent → *Maintenance Plan* (may Agent ang Standard edition), itago ang 14 na araw.
- [ ] **Bago mag-Post ng cutoff** at **bago magpatakbo ng bagong SQL script**: `2026-12-05_GoLive_Backup.sql`.
- [ ] Linggo-linggo: kopyahin ang pinakabagong `.bak` palabas ng server (USB / ibang PC / cloud ng company).
- [ ] Minsan sa isang buwan: subukang i-restore sa LOCAL — ang backup na hindi pa nasusubukang i-restore ay hindi pa sigurado.
- [ ] Itago sa ligtas na lugar: Settings PIN, password ng `payroll_app`, admin account ng app.
      (Hindi kailangang i-backup ang `C:\ProgramData\PayrollApp` — mas mabilis i-setup ulit gamit ang Setup + PIN + DB Settings.)

## H. Troubleshooting

| Sintomas | Malamang na dahilan | Gagawin |
|---|---|---|
| "pre-login handshake" / "SSL Provider" error sa isang PC lang | **Hula:** TLS 1.0 lang ang kaya ng SQL 2008 R2 **RTM**; baka naka-off ang TLS 1.0 sa Windows ng PC na iyon (mas posible sa bagong Windows 11) | Ipakita sa akin ang buong error mula sa log. Ang pangmatagalang ayos ay i-update ang SQL Server 2008 R2 sa SP3 + TLS 1.2 update (kailangan ng IT/DBA approval) |
| Schema warning bago ang Login | May kulang na SQL script sa SERVER | Section C |
| "needs administrator rights" kapag nagse-save ng DB settings | Normal — admin lang ang unang setup | `Payroll.exe --db-settings` sa Command Prompt (Run as administrator) |
| Nakalimutan ang PIN | — | `Payroll.exe --set-settings-pin <bagong PIN>` (Run as administrator) |
| Nakalimutan ang password / naka-lock | — | `Payroll.exe --reset-password <username> <bagong password>` |
| Ayaw mag-upgrade ("file in use") | Bukas ang Payroll.exe sa ibang Windows user | Pa-sign out ang user o i-restart ang PC, tapos Setup ulit |

`Payroll.exe` ay nasa `C:\Program Files\PACSPORTS\Payroll\`.
