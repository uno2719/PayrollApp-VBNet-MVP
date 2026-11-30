/* =====================================================================
   000_Base_Schema.sql  -  BUONG schema ng PayrollDB (para sa BAGONG database lang)
   ---------------------------------------------------------------------
   Galing sa SSMS "Generate Scripts" ng SERVER (2026-11-30 4:46 PM), nilinis para:
     - walang CREATE DATABASE / file paths / ALTER DATABASE settings (iba-iba bawat server)
     - walang CREATE USER payroll_app (nasa 2026-11-30_Create_payroll_app_Login.sql na iyon)
     - totoong IDEMPOTENT: ang mga DEFAULT at FOREIGN KEY na walang sariling pangalan
       ay sinusuri na ayon sa COLUMN (dati: ayon sa random na system name, kaya
       sa ikalawang takbo ay mag-e-error o magdodoble).

   Kailan gagamitin:
     Bagong PC/server na walang PayrollDB pa (hal. bagong test DB, disaster recovery).
     HINDI kailangang patakbuhin sa LOCAL o SERVER na gumagana na ngayon
     (kung patakbuhin man, walang mababago - lahat ay "IF NOT EXISTS").

   Paano (bagong database):
     1. Sa SSMS: gumawa ng empty database (hal. PayrollDB), i-select ito sa dropdown.
     2. Patakbuhin ITO.
     3. Patakbuhin ang 2026-11-30_Create_payroll_app_Login.sql (login + user ng app).
     4. Patakbuhin ang 2026-12-01_SchemaVersion.sql (itatala ang lahat ng script bilang applied).
     5. Seed: Users (Payroll.exe --seed-admin), Modules, General Settings, Pay Cycles,
        Statutory/Tax tables - ilagay sa app o kopyahin galing sa SERVER.

   Compatible sa SQL Server 2008 R2 pataas.
   ===================================================================== */
SET NOCOUNT ON;
GO

/* Proteksyon: huwag patakbuhin sa system database (hal. kung nakalimutang i-select ang PayrollDB). */
DECLARE @db SYSNAME;
SET @db = DB_NAME();
IF @db IN (N'master', N'model', N'msdb', N'tempdb')
BEGIN
    RAISERROR('Naka-select ang system database (%s). I-select muna ang Payroll database sa SSMS, tapos patakbuhin ulit.', 16, 1, @db);
    SET NOEXEC ON;
END
GO

/****** Object:  Table [dbo].[tblBank]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblBank]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblBank](
	[BankId] [int] IDENTITY(1,1) NOT NULL,
	[BankCode] [varchar](20) NOT NULL,
	[BankName] [varchar](100) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[BankId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[BankCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblBonus]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblBonus]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblBonus](
	[BonusId] [int] IDENTITY(1,1) NOT NULL,
	[Code] [varchar](20) NOT NULL,
	[Description] [varchar](100) NOT NULL,
	[TaxFlag] [bit] NOT NULL,
	[SSSFlag] [bit] NOT NULL,
	[PhilHealthFlag] [bit] NOT NULL,
	[PagIbigFlag] [bit] NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
	[IsEssential] [bit] NOT NULL,
	[InputUnit] [tinyint] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[BonusId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblBonus_Code] UNIQUE NONCLUSTERED 
(
	[Code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblBranch]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblBranch]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblBranch](
	[BranchId] [int] IDENTITY(1,1) NOT NULL,
	[BranchCode] [varchar](20) NOT NULL,
	[BranchName] [varchar](100) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
	[WageArea] [nvarchar](60) NULL,
PRIMARY KEY CLUSTERED 
(
	[BranchId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[BranchCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblCategoryCode]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblCategoryCode]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblCategoryCode](
	[CategoryId] [int] IDENTITY(1,1) NOT NULL,
	[CategoryCode] [varchar](20) NOT NULL,
	[CategoryName] [varchar](100) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[CategoryId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[CategoryCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblCompany]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblCompany]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblCompany](
	[CompanyId] [int] IDENTITY(1,1) NOT NULL,
	[CompanyCode] [nvarchar](20) NOT NULL,
	[CompanyName] [nvarchar](200) NOT NULL,
	[Industry] [nvarchar](100) NULL,
	[Country] [nvarchar](100) NULL,
	[PostCode] [nvarchar](20) NULL,
	[TelephoneNo] [nvarchar](50) NULL,
	[FaxNo] [nvarchar](50) NULL,
	[ContactPersonEmail] [nvarchar](150) NULL,
	[Address1] [nvarchar](200) NULL,
	[Address2] [nvarchar](200) NULL,
	[Address3] [nvarchar](200) NULL,
	[SECRegistrationNo] [nvarchar](50) NULL,
	[Website] [nvarchar](200) NULL,
	[LogoPath] [nvarchar](300) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime2](7) NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[UpdatedAt] [datetime2](7) NULL,
	[UpdatedBy] [nvarchar](100) NULL,
	[ContactPersonRecordId] [int] NULL,
PRIMARY KEY CLUSTERED 
(
	[CompanyId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblCompanyAgencyRegistration]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblCompanyAgencyRegistration]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblCompanyAgencyRegistration](
	[AgencyRegistrationId] [int] IDENTITY(1,1) NOT NULL,
	[AgencyType] [nvarchar](20) NOT NULL,
	[RegistrationNo] [nvarchar](50) NULL,
	[Branch] [nvarchar](100) NULL,
	[Address1] [nvarchar](200) NULL,
	[Address2] [nvarchar](200) NULL,
	[Address3] [nvarchar](200) NULL,
	[Country] [nvarchar](100) NULL,
	[PostCode] [nvarchar](20) NULL,
	[TelephoneNo] [nvarchar](50) NULL,
	[FaxNo] [nvarchar](50) NULL,
	[ContactPersonEmail] [nvarchar](150) NULL,
	[PersonInCharge1Email] [nvarchar](150) NULL,
	[PersonInCharge2Email] [nvarchar](150) NULL,
	[Remarks] [nvarchar](500) NULL,
	[CreatedAt] [datetime2](7) NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[UpdatedAt] [datetime2](7) NULL,
	[UpdatedBy] [nvarchar](100) NULL,
	[ContactPersonRecordId] [int] NULL,
	[PersonInCharge1RecordId] [int] NULL,
	[PersonInCharge2RecordId] [int] NULL,
PRIMARY KEY CLUSTERED 
(
	[AgencyRegistrationId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_CompanyAgencyRegistration_AgencyType] UNIQUE NONCLUSTERED 
(
	[AgencyType] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblCompanyBank]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblCompanyBank]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblCompanyBank](
	[BankId] [int] IDENTITY(1,1) NOT NULL,
	[BankName] [nvarchar](150) NOT NULL,
	[BankCode] [nvarchar](20) NULL,
	[AccountName] [nvarchar](150) NULL,
	[AccountNo] [nvarchar](50) NULL,
	[Branch] [nvarchar](100) NULL,
	[Address1] [nvarchar](200) NULL,
	[Address2] [nvarchar](200) NULL,
	[Address3] [nvarchar](200) NULL,
	[Country] [nvarchar](100) NULL,
	[PostCode] [nvarchar](20) NULL,
	[TelephoneNo] [nvarchar](50) NULL,
	[FaxNo] [nvarchar](50) NULL,
	[ContactPersonEmail] [nvarchar](150) NULL,
	[PersonInCharge1Email] [nvarchar](150) NULL,
	[PersonInCharge2Email] [nvarchar](150) NULL,
	[SwiftCode] [nvarchar](20) NULL,
	[BranchNo] [nvarchar](20) NULL,
	[CustomerID] [nvarchar](50) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime2](7) NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[UpdatedAt] [datetime2](7) NULL,
	[UpdatedBy] [nvarchar](100) NULL,
	[ContactPersonRecordId] [int] NULL,
	[PersonInCharge1RecordId] [int] NULL,
	[PersonInCharge2RecordId] [int] NULL,
PRIMARY KEY CLUSTERED 
(
	[BankId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblCompensation]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblCompensation](
	[CompensationId] [int] IDENTITY(1,1) NOT NULL,
	[Code] [varchar](20) NOT NULL,
	[Description] [varchar](100) NOT NULL,
	[TaxFlag] [bit] NOT NULL,
	[SSSFlag] [bit] NOT NULL,
	[PhilHealthFlag] [bit] NOT NULL,
	[PagIbigFlag] [bit] NOT NULL,
	[Component2316] [varchar](20) NULL,
	[DeminimisFlag] [bit] NOT NULL,
	[CeilingAmount] [decimal](18, 2) NOT NULL,
	[Frequency] [varchar](20) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
	[IsEssential] [bit] NOT NULL,
	[InputUnit] [tinyint] NOT NULL,
	[IsPayslipAllowance] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[CompensationId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblCompensation_Code] UNIQUE NONCLUSTERED 
(
	[Code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblCutoff]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblCutoff]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblCutoff](
	[CutoffID] [int] IDENTITY(1,1) NOT NULL,
	[CycleType] [nvarchar](20) NOT NULL,
	[CutoffYear] [int] NOT NULL,
	[CutoffStart] [date] NOT NULL,
	[CutoffEnd] [date] NOT NULL,
	[PayDate] [date] NULL,
	[CutoffLabel] [nvarchar](50) NULL,
	[Status] [tinyint] NOT NULL,
	[CreatedBy] [nvarchar](100) NOT NULL,
	[CreatedDate] [datetime2](7) NOT NULL,
	[ModifiedBy] [nvarchar](100) NULL,
	[ModifiedDate] [datetime2](7) NULL,
	[PeriodInMonth] [int] NULL,
	[LastProcessedBy] [nvarchar](100) NULL,
	[LastProcessedDate] [datetime2](0) NULL,
	[PostedBy] [nvarchar](200) NULL,
	[PostedDate] [datetime2](7) NULL,
 CONSTRAINT [PK__tblCutof__DA8CF50C60083D91] PRIMARY KEY CLUSTERED 
(
	[CutoffID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblDeduction]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblDeduction]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblDeduction](
	[DeductionId] [int] IDENTITY(1,1) NOT NULL,
	[Code] [varchar](20) NOT NULL,
	[Description] [varchar](100) NOT NULL,
	[TaxFlag] [bit] NOT NULL,
	[SSSFlag] [bit] NOT NULL,
	[PhilHealthFlag] [bit] NOT NULL,
	[PagIbigFlag] [bit] NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
	[IsEssential] [bit] NOT NULL,
	[InputUnit] [tinyint] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[DeductionId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblDeduction_Code] UNIQUE NONCLUSTERED 
(
	[Code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblDepartment]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblDepartment]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblDepartment](
	[DepartmentId] [int] IDENTITY(1,1) NOT NULL,
	[DepartmentCode] [varchar](20) NOT NULL,
	[DepartmentName] [varchar](100) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[DepartmentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[DepartmentCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblDocumentCategory]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblDocumentCategory]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblDocumentCategory](
	[CategoryId] [int] IDENTITY(1,1) NOT NULL,
	[CategoryName] [nvarchar](100) NOT NULL,
	[IsRequired] [bit] NOT NULL,
	[SortOrder] [int] NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
 CONSTRAINT [PK_tblDocumentCategory] PRIMARY KEY CLUSTERED 
(
	[CategoryId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblDocumentCategory_Name] UNIQUE NONCLUSTERED 
(
	[CategoryName] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmailSettings]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmailSettings]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmailSettings](
	[EmailSettingsId] [int] IDENTITY(1,1) NOT NULL,
	[SmtpHost] [varchar](255) NOT NULL,
	[SmtpPort] [int] NOT NULL,
	[SmtpUsername] [varchar](255) NULL,
	[SmtpPasswordEncrypted] [varchar](max) NULL,
	[UseSsl] [bit] NOT NULL,
	[CreatedAt] [datetime] NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
PRIMARY KEY CLUSTERED 
(
	[EmailSettingsId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmployee]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployee]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmployee](
	[RecordId] [int] IDENTITY(1,1) NOT NULL,
	[EmployeeNo] [varchar](20) NOT NULL,
	[FirstName] [varchar](50) NOT NULL,
	[MiddleName] [varchar](50) NULL,
	[LastName] [varchar](50) NOT NULL,
	[Suffix] [varchar](10) NULL,
	[BirthDate] [date] NULL,
	[BirthPlace] [varchar](100) NULL,
	[Gender] [varchar](10) NULL,
	[CivilStatus] [varchar](20) NULL,
	[Religion] [varchar](50) NULL,
	[Citizenship] [varchar](50) NULL,
	[EmailAddress] [varchar](100) NULL,
	[ContactNo] [varchar](20) NULL,
	[MailAddress1] [varchar](100) NULL,
	[MailAddress2] [varchar](100) NULL,
	[MailZipCode] [varchar](10) NULL,
	[PermanentAddress1] [varchar](100) NULL,
	[PermanentAddress2] [varchar](100) NULL,
	[PermanentZipCode] [varchar](10) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedAt] [datetime] NULL,
	[DeletedBy] [varchar](20) NULL,
	[PhotoPath] [nvarchar](300) NULL,
PRIMARY KEY CLUSTERED 
(
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[EmployeeNo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_Employee_EmployeeNo] UNIQUE NONCLUSTERED 
(
	[EmployeeNo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmployeeDocument]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeDocument]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmployeeDocument](
	[DocumentId] [int] IDENTITY(1,1) NOT NULL,
	[RecordId] [int] NOT NULL,
	[CategoryId] [int] NOT NULL,
	[FileName] [nvarchar](260) NOT NULL,
	[StoredPath] [nvarchar](400) NOT NULL,
	[FileSizeBytes] [bigint] NOT NULL,
	[Remarks] [nvarchar](500) NULL,
	[IsDeleted] [bit] NOT NULL,
	[DeletedAt] [datetime] NULL,
	[DeletedBy] [varchar](50) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
 CONSTRAINT [PK_tblEmployeeDocument] PRIMARY KEY CLUSTERED 
(
	[DocumentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmployeeEarnings]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmployeeEarnings](
	[EarningsId] [int] IDENTITY(1,1) NOT NULL,
	[RecordId] [int] NOT NULL,
	[BasicSalary] [decimal](18, 2) NULL,
	[DailyRate] [decimal](18, 2) NULL,
	[HourlyRate] [decimal](18, 2) NULL,
	[DaysInYear] [int] NULL,
	[WorkHourPer] [decimal](5, 3) NULL,
	[PayrollFlag] [bit] NOT NULL,
	[MinimumWage] [bit] NOT NULL,
	[PayCycle] [varchar](20) NULL,
	[TaxFlag] [varchar](20) NULL,
	[PayBy] [varchar](20) NULL,
	[BankId] [int] NULL,
	[BankName] [varchar](100) NULL,
	[BankAccount] [varchar](50) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
 CONSTRAINT [PK__tblEmplo__79934E4F5FB337D6] PRIMARY KEY CLUSTERED 
(
	[EarningsId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ__tblEmplo__FBDF78E8628FA481] UNIQUE NONCLUSTERED 
(
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmployeeEmployment]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmployeeEmployment](
	[EmploymentId] [int] IDENTITY(1,1) NOT NULL,
	[RecordId] [int] NOT NULL,
	[EmployeeStatus] [varchar](20) NULL,
	[EmploymentType] [varchar](20) NULL,
	[BranchId] [int] NULL,
	[DepartmentId] [int] NULL,
	[PositionId] [int] NULL,
	[CategoryId] [int] NULL,
	[JobClassId] [int] NULL,
	[SuperiorRecordId] [int] NULL,
	[LeaveGroupId] [int] NULL,
	[HolidayGroupId] [int] NULL,
	[ScheduleGroupId] [int] NULL,
	[DateJoined] [date] NULL,
	[DateRegularization] [date] NULL,
	[DateLastPromoted] [date] NULL,
	[DateLastIncremented] [date] NULL,
	[DateLastTransferred] [date] NULL,
	[DateResigned] [date] NULL,
	[DateRetired] [date] NULL,
	[DateTerminated] [date] NULL,
	[TimekeepingControlNo] [varchar](20) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
	[OriginalDateJoined] [date] NULL,
	[DateEndOfContract] [date] NULL,
	[ContractEndDate] [date] NULL,
	[DateProbationStart] [date] NULL,
PRIMARY KEY CLUSTERED 
(
	[EmploymentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmployeeFixTxn]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmployeeFixTxn](
	[FixTxnId] [int] IDENTITY(1,1) NOT NULL,
	[RecordId] [int] NOT NULL,
	[TxnCategory] [nvarchar](30) NOT NULL,
	[TxnCode] [nvarchar](40) NOT NULL,
	[Amount] [decimal](12, 2) NOT NULL,
	[StartYear] [smallint] NOT NULL,
	[StartMonth] [tinyint] NOT NULL,
	[EndYear] [smallint] NULL,
	[EndMonth] [tinyint] NULL,
	[Frequency] [varchar](20) NOT NULL,
	[PayOn] [varchar](20) NULL,
	[IsActive] [bit] NOT NULL,
	[Remarks] [nvarchar](500) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
 CONSTRAINT [PK_tblEmployeeFixTxn] PRIMARY KEY CLUSTERED 
(
	[FixTxnId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmployeeLoan]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmployeeLoan](
	[EmployeeLoanId] [int] IDENTITY(1,1) NOT NULL,
	[EmployeeRecordId] [int] NOT NULL,
	[LoanCode] [varchar](20) NOT NULL,
	[InputDate] [date] NOT NULL,
	[LoanStartDate] [date] NOT NULL,
	[Frequency] [varchar](30) NOT NULL,
	[AmortizationMethod] [varchar](20) NOT NULL,
	[InterestMethod] [varchar](20) NOT NULL,
	[InterestRate] [decimal](9, 4) NOT NULL,
	[Terms] [int] NOT NULL,
	[PrincipalAmount] [decimal](18, 2) NOT NULL,
	[InterestAmount] [decimal](18, 2) NOT NULL,
	[TotalLoanAmount] [decimal](18, 2) NOT NULL,
	[PrincipalAmortization] [decimal](18, 2) NOT NULL,
	[InterestAmortization] [decimal](18, 2) NOT NULL,
	[TotalAmortization] [decimal](18, 2) NOT NULL,
	[Status] [varchar](20) NOT NULL,
	[CompletedAt] [datetime] NULL,
	[Remark] [nvarchar](500) NULL,
	[CreatedAt] [datetime] NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
	[RatePeriod] [varchar](20) NOT NULL,
	[AmortBasis] [varchar](20) NOT NULL,
	[OffsetByLoanId] [int] NULL,
	[OffsetDate] [date] NULL,
	[OffsetCredit] [decimal](18, 2) NOT NULL,
	[OffsetCreditMode] [varchar](10) NULL,
	[OffsetRefundTxnId] [int] NULL,
 CONSTRAINT [PK_tblEmployeeLoan] PRIMARY KEY CLUSTERED 
(
	[EmployeeLoanId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmployeeLoanSchedule]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmployeeLoanSchedule](
	[ScheduleId] [int] IDENTITY(1,1) NOT NULL,
	[EmployeeLoanId] [int] NOT NULL,
	[InstallmentNo] [int] NOT NULL,
	[ScheduledDate] [date] NOT NULL,
	[PrincipalDue] [decimal](18, 2) NOT NULL,
	[InterestDue] [decimal](18, 2) NOT NULL,
	[AmountDue] [decimal](18, 2) NOT NULL,
	[AmountPaid] [decimal](18, 2) NOT NULL,
	[PaidDate] [date] NULL,
	[IsPaid] [bit] NOT NULL,
	[PayrollRefNo] [varchar](50) NULL,
	[Remark] [nvarchar](250) NULL,
	[CreatedAt] [datetime] NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
 CONSTRAINT [PK_tblEmployeeLoanSchedule] PRIMARY KEY CLUSTERED 
(
	[ScheduleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmployeeMovement]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeMovement]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmployeeMovement](
	[MovementId] [int] IDENTITY(1,1) NOT NULL,
	[RecordId] [int] NOT NULL,
	[MovementType] [varchar](30) NOT NULL,
	[EffectiveDate] [date] NOT NULL,
	[FromValue] [nvarchar](400) NULL,
	[ToValue] [nvarchar](400) NULL,
	[Remarks] [nvarchar](500) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
 CONSTRAINT [PK_tblEmployeeMovement] PRIMARY KEY CLUSTERED 
(
	[MovementId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblEmployeeStatutory]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeStatutory]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblEmployeeStatutory](
	[StatutoryId] [int] IDENTITY(1,1) NOT NULL,
	[RecordId] [int] NOT NULL,
	[TIN] [varchar](20) NULL,
	[SSSNo] [varchar](20) NULL,
	[PagIBIGNo] [varchar](20) NULL,
	[PagIBIGVoluntary] [decimal](18, 2) NULL,
	[PhilHealthNo] [varchar](20) NULL,
	[FixTax] [decimal](18, 2) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[StatutoryId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblGeneralSettings]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblGeneralSettings](
	[GeneralSettingsId] [int] IDENTITY(1,1) NOT NULL,
	[BonusCeiling] [decimal](18, 2) NOT NULL,
	[TotalDaysPerYear] [int] NOT NULL,
	[WorkHourPerDay] [decimal](5, 2) NOT NULL,
	[AmountPrecision] [int] NOT NULL,
	[PercentPrecision] [int] NOT NULL,
	[BasicSalaryCodePlusId] [int] NULL,
	[BasicSalaryCodeMinusId] [int] NULL,
	[AbsentCodeId] [int] NULL,
	[LateInCodeId] [int] NULL,
	[EarlyOutCodeId] [int] NULL,
	[SSSBasedOn] [varchar](30) NOT NULL,
	[PhilHealthBasedOn] [varchar](30) NOT NULL,
	[CreatedAt] [datetime] NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
	[DailyRateMonthlyFactor] [decimal](5, 2) NOT NULL,
	[ProbationMonths] [int] NOT NULL,
	[FileStorageRoot] [nvarchar](500) NULL,
	[LoanRefundCodeId] [int] NULL,
	[ContractMonths] [int] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[GeneralSettingsId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblHoliday]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblHoliday](
	[HolidayId] [int] IDENTITY(1,1) NOT NULL,
	[Code] [varchar](20) NOT NULL,
	[Description] [varchar](100) NOT NULL,
	[TaxFlag] [bit] NOT NULL,
	[SSSFlag] [bit] NOT NULL,
	[PhilHealthFlag] [bit] NOT NULL,
	[PagIbigFlag] [bit] NOT NULL,
	[Rate] [decimal](18, 2) NOT NULL,
	[MapCode] [varchar](20) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
	[IsEssential] [bit] NOT NULL,
	[InputUnit] [tinyint] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[HolidayId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblHoliday_Code] UNIQUE NONCLUSTERED 
(
	[Code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblHolidayGroup]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblHolidayGroup]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblHolidayGroup](
	[HolidayGroupId] [int] IDENTITY(1,1) NOT NULL,
	[HolidayGroupCode] [varchar](20) NOT NULL,
	[HolidayGroupName] [varchar](100) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[HolidayGroupId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[HolidayGroupCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblIncomeTaxDaily]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxDaily]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblIncomeTaxDaily](
	[IncomeTaxDailyId] [int] IDENTITY(1,1) NOT NULL,
	[SalaryFrom] [decimal](18, 2) NOT NULL,
	[SalaryTo] [decimal](18, 2) NOT NULL,
	[TaxPercentage] [decimal](5, 2) NOT NULL,
	[FixTaxAmount] [decimal](18, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [nvarchar](100) NULL,
PRIMARY KEY CLUSTERED 
(
	[IncomeTaxDailyId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblIncomeTaxMonthly]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxMonthly]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblIncomeTaxMonthly](
	[IncomeTaxMonthlyId] [int] IDENTITY(1,1) NOT NULL,
	[SalaryFrom] [decimal](18, 2) NOT NULL,
	[SalaryTo] [decimal](18, 2) NOT NULL,
	[TaxPercentage] [decimal](5, 2) NOT NULL,
	[FixTaxAmount] [decimal](18, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [nvarchar](100) NULL,
PRIMARY KEY CLUSTERED 
(
	[IncomeTaxMonthlyId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblIncomeTaxSemiMonthly]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxSemiMonthly]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblIncomeTaxSemiMonthly](
	[IncomeTaxSemiMonthlyId] [int] IDENTITY(1,1) NOT NULL,
	[SalaryFrom] [decimal](18, 2) NOT NULL,
	[SalaryTo] [decimal](18, 2) NOT NULL,
	[TaxPercentage] [decimal](5, 2) NOT NULL,
	[FixTaxAmount] [decimal](18, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [nvarchar](100) NULL,
PRIMARY KEY CLUSTERED 
(
	[IncomeTaxSemiMonthlyId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblIncomeTaxWeekly]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxWeekly]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblIncomeTaxWeekly](
	[IncomeTaxWeeklyId] [int] IDENTITY(1,1) NOT NULL,
	[SalaryFrom] [decimal](18, 2) NOT NULL,
	[SalaryTo] [decimal](18, 2) NOT NULL,
	[TaxPercentage] [decimal](5, 2) NOT NULL,
	[FixTaxAmount] [decimal](18, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [nvarchar](100) NULL,
PRIMARY KEY CLUSTERED 
(
	[IncomeTaxWeeklyId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblIncomeTaxYearly]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxYearly]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblIncomeTaxYearly](
	[IncomeTaxYearlyId] [int] IDENTITY(1,1) NOT NULL,
	[SalaryFrom] [decimal](18, 2) NOT NULL,
	[SalaryTo] [decimal](18, 2) NOT NULL,
	[TaxPercentage] [decimal](5, 2) NOT NULL,
	[FixTaxAmount] [decimal](18, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [nvarchar](100) NULL,
PRIMARY KEY CLUSTERED 
(
	[IncomeTaxYearlyId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblJobClass]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblJobClass]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblJobClass](
	[JobClassId] [int] IDENTITY(1,1) NOT NULL,
	[JobClassCode] [varchar](20) NOT NULL,
	[JobClassName] [varchar](100) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[JobClassId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[JobClassCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblLeaveGroup]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblLeaveGroup]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblLeaveGroup](
	[LeaveGroupId] [int] IDENTITY(1,1) NOT NULL,
	[LeaveGroupCode] [varchar](20) NOT NULL,
	[LeaveGroupName] [varchar](100) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[LeaveGroupId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[LeaveGroupCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblLeaveRule]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblLeaveRule]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblLeaveRule](
	[LeaveRuleId] [int] IDENTITY(1,1) NOT NULL,
	[LeaveGroupId] [int] NOT NULL,
	[LeaveTypeId] [int] NOT NULL,
	[EntitlementMethod] [varchar](20) NOT NULL,
	[ComputeBasedOn] [varchar](30) NOT NULL,
	[PlotBasedOn] [varchar](30) NOT NULL,
	[AnniversaryPlotOn] [varchar](30) NOT NULL,
	[UnitOfMeasure] [varchar](10) NOT NULL,
	[HolidayIncluded] [bit] NOT NULL,
	[RequireAttachment] [bit] NOT NULL,
	[Monetize] [bit] NOT NULL,
	[ShowEntitlement] [bit] NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
PRIMARY KEY CLUSTERED 
(
	[LeaveRuleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_LeaveRule_GroupType] UNIQUE NONCLUSTERED 
(
	[LeaveGroupId] ASC,
	[LeaveTypeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblLeaveRuleBracket]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblLeaveRuleBracket]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblLeaveRuleBracket](
	[LeaveRuleBracketId] [int] IDENTITY(1,1) NOT NULL,
	[LeaveRuleId] [int] NOT NULL,
	[YosFrom] [decimal](5, 2) NOT NULL,
	[YosTo] [decimal](5, 2) NOT NULL,
	[Entitlement] [decimal](6, 2) NOT NULL,
	[AnniversaryCredit] [decimal](6, 2) NOT NULL,
	[Prorate] [bit] NOT NULL,
	[ForfeitOnMonth] [int] NOT NULL,
	[BF] [bit] NOT NULL,
	[BFMax] [decimal](6, 2) NOT NULL,
	[CreatedAt] [datetime] NULL,
	[CreatedBy] [varchar](50) NULL,
PRIMARY KEY CLUSTERED 
(
	[LeaveRuleBracketId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblLeaveType]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblLeaveType]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblLeaveType](
	[LeaveTypeId] [int] IDENTITY(1,1) NOT NULL,
	[LeaveTypeCode] [varchar](20) NOT NULL,
	[LeaveTypeName] [varchar](100) NOT NULL,
	[LeaveCategory] [varchar](20) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
PRIMARY KEY CLUSTERED 
(
	[LeaveTypeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblLoan]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblLoan]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblLoan](
	[LoanId] [int] IDENTITY(1,1) NOT NULL,
	[Code] [varchar](20) NOT NULL,
	[Description] [varchar](100) NOT NULL,
	[LoanType] [varchar](30) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
	[DefaultInterestMethod] [varchar](20) NULL,
	[DefaultInterestRate] [decimal](9, 4) NULL,
	[DefaultRatePeriod] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[LoanId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblLoan_Code] UNIQUE NONCLUSTERED 
(
	[Code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblMinimumWage]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblMinimumWage]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblMinimumWage](
	[MinimumWageId] [int] IDENTITY(1,1) NOT NULL,
	[WageArea] [nvarchar](60) NOT NULL,
	[EffectiveDate] [date] NOT NULL,
	[DailyRate] [decimal](12, 2) NOT NULL,
	[WageOrderNo] [nvarchar](50) NULL,
	[Remarks] [nvarchar](300) NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
 CONSTRAINT [PK_tblMinimumWage] PRIMARY KEY CLUSTERED 
(
	[MinimumWageId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblMinimumWage_Area_Date] UNIQUE NONCLUSTERED 
(
	[WageArea] ASC,
	[EffectiveDate] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblModules]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblModules]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblModules](
	[RecordId] [int] IDENTITY(1,1) NOT NULL,
	[ModuleCode] [nvarchar](50) NOT NULL,
	[ModuleName] [nvarchar](100) NOT NULL,
	[Description] [nvarchar](255) NULL,
	[SortOrder] [int] NOT NULL,
	[IsActive] [bit] NOT NULL,
	[GroupName] [varchar](50) NULL,
	[CreatedAt] [datetime] NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
 CONSTRAINT [PK__tblModul__FBDF78E932AB8735] PRIMARY KEY CLUSTERED 
(
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ__tblModul__EB27D4333587F3E0] UNIQUE NONCLUSTERED 
(
	[ModuleCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblOvertime]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblOvertime](
	[OvertimeId] [int] IDENTITY(1,1) NOT NULL,
	[Code] [varchar](20) NOT NULL,
	[Description] [varchar](100) NOT NULL,
	[TaxFlag] [bit] NOT NULL,
	[SSSFlag] [bit] NOT NULL,
	[PhilHealthFlag] [bit] NOT NULL,
	[PagIbigFlag] [bit] NOT NULL,
	[Rate] [decimal](18, 2) NOT NULL,
	[MapCode] [varchar](20) NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
	[IsEssential] [bit] NOT NULL,
	[InputUnit] [tinyint] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[OvertimeId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblOvertime_Code] UNIQUE NONCLUSTERED 
(
	[Code] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPayCycle]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPayCycle]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPayCycle](
	[PayCycleId] [int] IDENTITY(1,1) NOT NULL,
	[PayCycleType] [nvarchar](20) NOT NULL,
	[RateBasis] [tinyint] NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime2](0) NULL,
	[CreatedBy] [nvarchar](100) NULL,
	[UpdatedAt] [datetime2](0) NULL,
	[UpdatedBy] [nvarchar](100) NULL,
 CONSTRAINT [PK_tblPayCycle] PRIMARY KEY CLUSTERED 
(
	[PayCycleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblPayCycle_Type] UNIQUE NONCLUSTERED 
(
	[PayCycleType] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPayCycleCounter]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPayCycleCounter]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPayCycleCounter](
	[PayCycleCounterId] [int] IDENTITY(1,1) NOT NULL,
	[PayCycleType] [varchar](20) NOT NULL,
	[CurrentYear] [int] NOT NULL,
	[CurrentPeriod] [int] NOT NULL,
	[CurrentCutoffCode] [varchar](10) NOT NULL,
	[CreatedAt] [datetime] NULL,
	[CreatedBy] [varchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](50) NULL,
PRIMARY KEY CLUSTERED 
(
	[PayCycleCounterId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_PayCycleCounter_Type] UNIQUE NONCLUSTERED 
(
	[PayCycleType] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPayCyclePeriod]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPayCyclePeriod]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPayCyclePeriod](
	[PayCyclePeriodId] [int] IDENTITY(1,1) NOT NULL,
	[PayCycleId] [int] NOT NULL,
	[PeriodNo] [tinyint] NOT NULL,
	[FromDay] [tinyint] NOT NULL,
	[FromMonthOffset] [smallint] NOT NULL,
	[ToDay] [tinyint] NOT NULL,
	[ToMonthOffset] [smallint] NOT NULL,
	[PayDay] [tinyint] NOT NULL,
	[CreatedAt] [datetime2](0) NULL,
	[CreatedBy] [nvarchar](100) NULL,
 CONSTRAINT [PK_tblPayCyclePeriod] PRIMARY KEY CLUSTERED 
(
	[PayCyclePeriodId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblPayCyclePeriod_No] UNIQUE NONCLUSTERED 
(
	[PayCycleId] ASC,
	[PeriodNo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPayrollExportLog]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollExportLog]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPayrollExportLog](
	[ExportId] [int] IDENTITY(1,1) NOT NULL,
	[CutoffID] [int] NOT NULL,
	[BatchId] [uniqueidentifier] NOT NULL,
	[ListGroup] [varchar](20) NOT NULL,
	[Format] [varchar](20) NOT NULL,
	[FileName] [nvarchar](260) NULL,
	[FilePath] [nvarchar](500) NULL,
	[EmployeeCount] [int] NOT NULL,
	[TotalAmount] [decimal](18, 2) NOT NULL,
	[IsCombined] [bit] NOT NULL,
	[ProcessedStamp] [datetime2](0) NULL,
	[ExportedBy] [nvarchar](200) NULL,
	[ExportedDate] [datetime2](7) NOT NULL,
 CONSTRAINT [PK_tblPayrollExportLog] PRIMARY KEY CLUSTERED 
(
	[ExportId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPayrollInputTxn]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollInputTxn]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPayrollInputTxn](
	[TxnID] [int] IDENTITY(1,1) NOT NULL,
	[CutoffID] [int] NOT NULL,
	[RecordId] [int] NOT NULL,
	[TxnCategory] [nvarchar](15) NOT NULL,
	[TxnCode] [nvarchar](20) NOT NULL,
	[Qty] [decimal](10, 2) NOT NULL,
	[Rate] [decimal](12, 2) NOT NULL,
	[TxnSrc] [nvarchar](10) NOT NULL,
	[ModifiedBy] [nvarchar](100) NULL,
	[ModifiedDate] [datetime2](7) NULL,
 CONSTRAINT [PK__tblPayro__C19608746F4A8121] PRIMARY KEY CLUSTERED 
(
	[TxnID] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_PayrollInputTxn] UNIQUE NONCLUSTERED 
(
	[CutoffID] ASC,
	[RecordId] ASC,
	[TxnCode] ASC,
	[TxnSrc] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPayrollResult]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPayrollResult](
	[ResultId] [int] IDENTITY(1,1) NOT NULL,
	[CutoffID] [int] NOT NULL,
	[RecordId] [int] NOT NULL,
	[EmployeeNo] [nvarchar](50) NULL,
	[EmployeeName] [nvarchar](200) NULL,
	[PayCycle] [nvarchar](50) NULL,
	[RateBasis] [tinyint] NOT NULL,
	[PeriodInMonth] [int] NULL,
	[DaysWorked] [decimal](9, 2) NULL,
	[BasicSalary] [decimal](18, 2) NULL,
	[DailyRate] [decimal](18, 4) NULL,
	[HourlyRate] [decimal](18, 4) NULL,
	[DaysInYear] [int] NULL,
	[WorkHourPer] [decimal](9, 2) NULL,
	[DailyRateMonthlyFactor] [decimal](9, 2) NULL,
	[IsMinimumWage] [bit] NOT NULL,
	[BasicPay] [decimal](18, 2) NOT NULL,
	[GrossPay] [decimal](18, 2) NOT NULL,
	[TaxGross] [decimal](18, 2) NOT NULL,
	[SSSBase] [decimal](18, 2) NOT NULL,
	[PhilHealthBase] [decimal](18, 2) NOT NULL,
	[PagIbigBase] [decimal](18, 2) NOT NULL,
	[SSSLookupBase] [decimal](18, 2) NOT NULL,
	[PhilHealthLookupBase] [decimal](18, 2) NOT NULL,
	[PagIbigLookupBase] [decimal](18, 2) NOT NULL,
	[SSSEE] [decimal](18, 2) NOT NULL,
	[SSSMPFEE] [decimal](18, 2) NOT NULL,
	[PhilHealthEE] [decimal](18, 2) NOT NULL,
	[PagIbigEE] [decimal](18, 2) NOT NULL,
	[SSSER] [decimal](18, 2) NOT NULL,
	[SSSMPFER] [decimal](18, 2) NOT NULL,
	[ECC] [decimal](18, 2) NOT NULL,
	[PhilHealthER] [decimal](18, 2) NOT NULL,
	[PagIbigER] [decimal](18, 2) NOT NULL,
	[TaxableIncome] [decimal](18, 2) NOT NULL,
	[WithholdingTax] [decimal](18, 2) NOT NULL,
	[LoanDeduction] [decimal](18, 2) NOT NULL,
	[OtherDeduction] [decimal](18, 2) NOT NULL,
	[TotalDeduction] [decimal](18, 2) NOT NULL,
	[NetPay] [decimal](18, 2) NOT NULL,
	[HasWarnings] [bit] NOT NULL,
	[WarningText] [nvarchar](1000) NULL,
	[ProcessedBy] [nvarchar](100) NULL,
	[ProcessedDate] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_tblPayrollResult] PRIMARY KEY CLUSTERED 
(
	[ResultId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPayrollResultBracket]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollResultBracket]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPayrollResultBracket](
	[BracketSnapId] [int] IDENTITY(1,1) NOT NULL,
	[ResultId] [int] NOT NULL,
	[Agency] [varchar](20) NOT NULL,
	[SourceTable] [nvarchar](60) NULL,
	[SourceId] [int] NULL,
	[BasisAmount] [decimal](18, 2) NOT NULL,
	[SalaryFrom] [decimal](18, 2) NOT NULL,
	[SalaryTo] [decimal](18, 2) NOT NULL,
	[EEShare] [decimal](18, 4) NULL,
	[EEContriType] [nvarchar](20) NULL,
	[ERShare] [decimal](18, 4) NULL,
	[ERContriType] [nvarchar](20) NULL,
	[ECCAmount] [decimal](18, 2) NULL,
	[EEMPF] [decimal](18, 2) NULL,
	[ERMPF] [decimal](18, 2) NULL,
	[TaxPercentage] [decimal](9, 4) NULL,
	[FixTaxAmount] [decimal](18, 2) NULL,
	[MonthlyEE] [decimal](18, 2) NULL,
	[MonthlyER] [decimal](18, 2) NULL,
	[SharePercent] [decimal](9, 4) NULL,
 CONSTRAINT [PK_tblPayrollResultBracket] PRIMARY KEY CLUSTERED 
(
	[BracketSnapId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPayrollResultLine]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPayrollResultLine](
	[LineId] [int] IDENTITY(1,1) NOT NULL,
	[ResultId] [int] NOT NULL,
	[CutoffID] [int] NOT NULL,
	[RecordId] [int] NOT NULL,
	[SeqNo] [int] NOT NULL,
	[LineType] [varchar](10) NOT NULL,
	[Category] [varchar](20) NOT NULL,
	[Code] [nvarchar](50) NULL,
	[Description] [nvarchar](200) NULL,
	[Qty] [decimal](18, 4) NOT NULL,
	[Unit] [nvarchar](20) NULL,
	[RateUsed] [decimal](18, 4) NOT NULL,
	[Amount] [decimal](18, 2) NOT NULL,
	[TaxFlag] [bit] NOT NULL,
	[SSSFlag] [bit] NOT NULL,
	[PhilHealthFlag] [bit] NOT NULL,
	[PagIbigFlag] [bit] NOT NULL,
	[RefId] [int] NULL,
	[Remark] [nvarchar](200) NULL,
 CONSTRAINT [PK_tblPayrollResultLine] PRIMARY KEY CLUSTERED 
(
	[LineId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPayslipEmailLog]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPayslipEmailLog]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPayslipEmailLog](
	[EmailLogId] [int] IDENTITY(1,1) NOT NULL,
	[CutoffID] [int] NOT NULL,
	[RecordId] [int] NOT NULL,
	[EmailAddress] [nvarchar](200) NULL,
	[IsSuccess] [bit] NOT NULL,
	[ErrorMessage] [nvarchar](1000) NULL,
	[IncludeAllowance] [bit] NOT NULL,
	[SentBy] [nvarchar](200) NULL,
	[SentDate] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_tblPayslipEmailLog] PRIMARY KEY CLUSTERED 
(
	[EmailLogId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblPosition]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblPosition]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblPosition](
	[PositionId] [int] IDENTITY(1,1) NOT NULL,
	[PositionCode] [varchar](20) NOT NULL,
	[PositionName] [varchar](100) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[PositionId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[PositionCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblScheduleGroup]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblScheduleGroup]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblScheduleGroup](
	[ScheduleGroupId] [int] IDENTITY(1,1) NOT NULL,
	[ScheduleGroupCode] [varchar](20) NOT NULL,
	[ScheduleGroupName] [varchar](100) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](20) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](20) NULL,
PRIMARY KEY CLUSTERED 
(
	[ScheduleGroupId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[ScheduleGroupCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblStatutoryPagIbig]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblStatutoryPagIbig](
	[PagIbigId] [int] IDENTITY(1,1) NOT NULL,
	[SalaryFrom] [decimal](12, 2) NOT NULL,
	[SalaryTo] [decimal](12, 2) NOT NULL,
	[EEShare] [decimal](12, 2) NOT NULL,
	[EEContriType] [varchar](20) NOT NULL,
	[ERShare] [decimal](12, 2) NOT NULL,
	[ERContriType] [varchar](20) NOT NULL,
	[ECCAmount] [decimal](12, 2) NOT NULL,
	[EEMPF] [decimal](12, 2) NOT NULL,
	[ERMPF] [decimal](12, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](100) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](100) NULL,
PRIMARY KEY CLUSTERED 
(
	[PagIbigId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblStatutoryPhilHealth]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblStatutoryPhilHealth](
	[PhilHealthId] [int] IDENTITY(1,1) NOT NULL,
	[SalaryFrom] [decimal](12, 2) NOT NULL,
	[SalaryTo] [decimal](12, 2) NOT NULL,
	[EEShare] [decimal](12, 2) NOT NULL,
	[EEContriType] [varchar](20) NOT NULL,
	[ERShare] [decimal](12, 2) NOT NULL,
	[ERContriType] [varchar](20) NOT NULL,
	[ECCAmount] [decimal](12, 2) NOT NULL,
	[EEMPF] [decimal](12, 2) NOT NULL,
	[ERMPF] [decimal](12, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](100) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](100) NULL,
PRIMARY KEY CLUSTERED 
(
	[PhilHealthId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblStatutorySchedule]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblStatutorySchedule]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblStatutorySchedule](
	[ScheduleId] [int] IDENTITY(1,1) NOT NULL,
	[PayCycleType] [nvarchar](30) NOT NULL,
	[Agency] [nvarchar](10) NOT NULL,
	[PeriodNo] [int] NOT NULL,
	[SharePercent] [decimal](5, 2) NOT NULL,
	[VoluntaryMode] [tinyint] NULL,
	[CreatedAt] [datetime2](0) NOT NULL,
	[CreatedBy] [nvarchar](50) NULL,
	[UpdatedAt] [datetime2](0) NULL,
	[UpdatedBy] [nvarchar](50) NULL,
 CONSTRAINT [PK_tblStatutorySchedule] PRIMARY KEY CLUSTERED 
(
	[ScheduleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_tblStatutorySchedule] UNIQUE NONCLUSTERED 
(
	[PayCycleType] ASC,
	[Agency] ASC,
	[PeriodNo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblStatutorySSS]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblStatutorySSS](
	[SSSId] [int] IDENTITY(1,1) NOT NULL,
	[SalaryFrom] [decimal](12, 2) NOT NULL,
	[SalaryTo] [decimal](12, 2) NOT NULL,
	[EEShare] [decimal](12, 2) NOT NULL,
	[EEContriType] [varchar](20) NOT NULL,
	[ERShare] [decimal](12, 2) NOT NULL,
	[ERContriType] [varchar](20) NOT NULL,
	[ECCAmount] [decimal](12, 2) NOT NULL,
	[EEMPF] [decimal](12, 2) NOT NULL,
	[ERMPF] [decimal](12, 2) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [varchar](100) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [varchar](100) NULL,
PRIMARY KEY CLUSTERED 
(
	[SSSId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblUserModuleAccess]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblUserModuleAccess]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblUserModuleAccess](
	[RecordId] [int] IDENTITY(1,1) NOT NULL,
	[UserId] [int] NOT NULL,
	[ModuleId] [int] NOT NULL,
	[CanView] [bit] NOT NULL,
	[CanEdit] [bit] NOT NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [nvarchar](50) NULL,
PRIMARY KEY CLUSTERED 
(
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
 CONSTRAINT [UQ_UserModule] UNIQUE NONCLUSTERED 
(
	[UserId] ASC,
	[ModuleId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
/****** Object:  Table [dbo].[tblUsers]    Script Date: 11/30/2026 4:46:19 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[tblUsers]') AND type in (N'U'))
BEGIN
CREATE TABLE [dbo].[tblUsers](
	[RecordId] [int] IDENTITY(1,1) NOT NULL,
	[Username] [nvarchar](50) NOT NULL,
	[PasswordHash] [nvarchar](255) NOT NULL,
	[PasswordSalt] [nvarchar](255) NOT NULL,
	[IsAdmin] [bit] NOT NULL,
	[EmployeeNo] [varchar](20) NOT NULL,
	[IsActive] [bit] NOT NULL,
	[IsDeleted] [bit] NOT NULL,
	[LastLoginDate] [datetime] NULL,
	[FailedLoginCount] [int] NOT NULL,
	[LockedUntil] [datetime] NULL,
	[CreatedAt] [datetime] NOT NULL,
	[CreatedBy] [nvarchar](50) NULL,
	[UpdatedAt] [datetime] NULL,
	[UpdatedBy] [nvarchar](50) NULL,
	[DeletedAt] [datetime] NULL,
	[DeletedBy] [nvarchar](50) NULL,
	[MustChangePassword] [bit] NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[Username] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY],
UNIQUE NONCLUSTERED 
(
	[EmployeeNo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
END
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_Cutoff_CycleType_Dates]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblCutoff]') AND name = N'IX_Cutoff_CycleType_Dates')
CREATE NONCLUSTERED INDEX [IX_Cutoff_CycleType_Dates] ON [dbo].[tblCutoff]
(
	[CycleType] ASC,
	[CutoffStart] ASC,
	[CutoffEnd] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblEmployeeDocument_RecordId]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeDocument]') AND name = N'IX_tblEmployeeDocument_RecordId')
CREATE NONCLUSTERED INDEX [IX_tblEmployeeDocument_RecordId] ON [dbo].[tblEmployeeDocument]
(
	[RecordId] ASC,
	[IsDeleted] ASC,
	[CategoryId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblEmployeeFixTxn_RecordId]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]') AND name = N'IX_tblEmployeeFixTxn_RecordId')
CREATE NONCLUSTERED INDEX [IX_tblEmployeeFixTxn_RecordId] ON [dbo].[tblEmployeeFixTxn]
(
	[RecordId] ASC,
	[IsActive] ASC
)
INCLUDE([TxnCategory],[TxnCode],[Amount],[StartYear],[StartMonth],[EndYear],[EndMonth],[Frequency],[PayOn]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_tblEmployeeLoan_Employee]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND name = N'IX_tblEmployeeLoan_Employee')
CREATE NONCLUSTERED INDEX [IX_tblEmployeeLoan_Employee] ON [dbo].[tblEmployeeLoan]
(
	[EmployeeRecordId] ASC,
	[Status] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblEmployeeLoan_OffsetByLoanId]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND name = N'IX_tblEmployeeLoan_OffsetByLoanId')
CREATE NONCLUSTERED INDEX [IX_tblEmployeeLoan_OffsetByLoanId] ON [dbo].[tblEmployeeLoan]
(
	[OffsetByLoanId] ASC
)
WHERE ([OffsetByLoanId] IS NOT NULL)
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblEmployeeLoanSchedule_Loan]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]') AND name = N'IX_tblEmployeeLoanSchedule_Loan')
CREATE NONCLUSTERED INDEX [IX_tblEmployeeLoanSchedule_Loan] ON [dbo].[tblEmployeeLoanSchedule]
(
	[EmployeeLoanId] ASC,
	[InstallmentNo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblEmployeeLoanSchedule_Unpaid]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]') AND name = N'IX_tblEmployeeLoanSchedule_Unpaid')
CREATE NONCLUSTERED INDEX [IX_tblEmployeeLoanSchedule_Unpaid] ON [dbo].[tblEmployeeLoanSchedule]
(
	[EmployeeLoanId] ASC,
	[IsPaid] ASC,
	[ScheduledDate] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblEmployeeMovement_RecordId]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblEmployeeMovement]') AND name = N'IX_tblEmployeeMovement_RecordId')
CREATE NONCLUSTERED INDEX [IX_tblEmployeeMovement_RecordId] ON [dbo].[tblEmployeeMovement]
(
	[RecordId] ASC,
	[EffectiveDate] DESC,
	[MovementId] DESC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [UX_tblIncomeTaxDaily_SalaryFrom]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxDaily]') AND name = N'UX_tblIncomeTaxDaily_SalaryFrom')
CREATE UNIQUE NONCLUSTERED INDEX [UX_tblIncomeTaxDaily_SalaryFrom] ON [dbo].[tblIncomeTaxDaily]
(
	[SalaryFrom] ASC
)
WHERE ([IsActive]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [UX_tblIncomeTaxMonthly_SalaryFrom]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxMonthly]') AND name = N'UX_tblIncomeTaxMonthly_SalaryFrom')
CREATE UNIQUE NONCLUSTERED INDEX [UX_tblIncomeTaxMonthly_SalaryFrom] ON [dbo].[tblIncomeTaxMonthly]
(
	[SalaryFrom] ASC
)
WHERE ([IsActive]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [UX_tblIncomeTaxSemiMonthly_SalaryFrom]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxSemiMonthly]') AND name = N'UX_tblIncomeTaxSemiMonthly_SalaryFrom')
CREATE UNIQUE NONCLUSTERED INDEX [UX_tblIncomeTaxSemiMonthly_SalaryFrom] ON [dbo].[tblIncomeTaxSemiMonthly]
(
	[SalaryFrom] ASC
)
WHERE ([IsActive]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [UX_tblIncomeTaxWeekly_SalaryFrom]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxWeekly]') AND name = N'UX_tblIncomeTaxWeekly_SalaryFrom')
CREATE UNIQUE NONCLUSTERED INDEX [UX_tblIncomeTaxWeekly_SalaryFrom] ON [dbo].[tblIncomeTaxWeekly]
(
	[SalaryFrom] ASC
)
WHERE ([IsActive]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [UX_tblIncomeTaxYearly_SalaryFrom]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxYearly]') AND name = N'UX_tblIncomeTaxYearly_SalaryFrom')
CREATE UNIQUE NONCLUSTERED INDEX [UX_tblIncomeTaxYearly_SalaryFrom] ON [dbo].[tblIncomeTaxYearly]
(
	[SalaryFrom] ASC
)
WHERE ([IsActive]=(1))
WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [UX_tblModules_ModuleCode]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblModules]') AND name = N'UX_tblModules_ModuleCode')
CREATE UNIQUE NONCLUSTERED INDEX [UX_tblModules_ModuleCode] ON [dbo].[tblModules]
(
	[ModuleCode] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
SET ANSI_PADDING ON
GO
/****** Object:  Index [IX_tblPayrollExportLog_Cutoff]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollExportLog]') AND name = N'IX_tblPayrollExportLog_Cutoff')
CREATE NONCLUSTERED INDEX [IX_tblPayrollExportLog_Cutoff] ON [dbo].[tblPayrollExportLog]
(
	[CutoffID] ASC,
	[ListGroup] ASC,
	[ProcessedStamp] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_PayrollInputTxn_Cutoff_Employee]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollInputTxn]') AND name = N'IX_PayrollInputTxn_Cutoff_Employee')
CREATE NONCLUSTERED INDEX [IX_PayrollInputTxn_Cutoff_Employee] ON [dbo].[tblPayrollInputTxn]
(
	[CutoffID] ASC,
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [UX_tblPayrollResult_Cutoff_Record]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND name = N'UX_tblPayrollResult_Cutoff_Record')
CREATE UNIQUE NONCLUSTERED INDEX [UX_tblPayrollResult_Cutoff_Record] ON [dbo].[tblPayrollResult]
(
	[CutoffID] ASC,
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblPayrollResultBracket_Result]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollResultBracket]') AND name = N'IX_tblPayrollResultBracket_Result')
CREATE NONCLUSTERED INDEX [IX_tblPayrollResultBracket_Result] ON [dbo].[tblPayrollResultBracket]
(
	[ResultId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblPayrollResultLine_Cutoff]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND name = N'IX_tblPayrollResultLine_Cutoff')
CREATE NONCLUSTERED INDEX [IX_tblPayrollResultLine_Cutoff] ON [dbo].[tblPayrollResultLine]
(
	[CutoffID] ASC,
	[RecordId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblPayrollResultLine_RefId]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND name = N'IX_tblPayrollResultLine_RefId')
CREATE NONCLUSTERED INDEX [IX_tblPayrollResultLine_RefId] ON [dbo].[tblPayrollResultLine]
(
	[RefId] ASC
)
INCLUDE([Category],[Remark]) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblPayrollResultLine_Result]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND name = N'IX_tblPayrollResultLine_Result')
CREATE NONCLUSTERED INDEX [IX_tblPayrollResultLine_Result] ON [dbo].[tblPayrollResultLine]
(
	[ResultId] ASC,
	[SeqNo] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
/****** Object:  Index [IX_tblPayslipEmailLog_Cutoff]    Script Date: 11/30/2026 4:46:19 PM ******/
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE object_id = OBJECT_ID(N'[dbo].[tblPayslipEmailLog]') AND name = N'IX_tblPayslipEmailLog_Cutoff')
CREATE NONCLUSTERED INDEX [IX_tblPayslipEmailLog_Cutoff] ON [dbo].[tblPayslipEmailLog]
(
	[CutoffID] ASC,
	[RecordId] ASC,
	[SentDate] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBank]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblBank] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBank]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblBank] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]') AND c.name = N'TaxFlag')
BEGIN
ALTER TABLE [dbo].[tblBonus] ADD  DEFAULT ((0)) FOR [TaxFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]') AND c.name = N'SSSFlag')
BEGIN
ALTER TABLE [dbo].[tblBonus] ADD  DEFAULT ((0)) FOR [SSSFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]') AND c.name = N'PhilHealthFlag')
BEGIN
ALTER TABLE [dbo].[tblBonus] ADD  DEFAULT ((0)) FOR [PhilHealthFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]') AND c.name = N'PagIbigFlag')
BEGIN
ALTER TABLE [dbo].[tblBonus] ADD  DEFAULT ((0)) FOR [PagIbigFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblBonus] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblBonus] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]') AND c.name = N'IsEssential')
BEGIN
ALTER TABLE [dbo].[tblBonus] ADD  DEFAULT ((0)) FOR [IsEssential]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]') AND c.name = N'InputUnit')
BEGIN
ALTER TABLE [dbo].[tblBonus] ADD  CONSTRAINT [DF_tblBonus_InputUnit]  DEFAULT ((3)) FOR [InputUnit]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBranch]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblBranch] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblBranch]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblBranch] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCategoryCode]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblCategoryCode] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCategoryCode]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblCategoryCode] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompany]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblCompany] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyBank]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblCompanyBank] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'TaxFlag')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  DEFAULT ((0)) FOR [TaxFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'SSSFlag')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  DEFAULT ((0)) FOR [SSSFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'PhilHealthFlag')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  DEFAULT ((0)) FOR [PhilHealthFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'PagIbigFlag')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  DEFAULT ((0)) FOR [PagIbigFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'DeminimisFlag')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  DEFAULT ((0)) FOR [DeminimisFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'CeilingAmount')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  DEFAULT ((0)) FOR [CeilingAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'IsEssential')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  DEFAULT ((0)) FOR [IsEssential]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'InputUnit')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  CONSTRAINT [DF_tblCompensation_InputUnit]  DEFAULT ((3)) FOR [InputUnit]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]') AND c.name = N'IsPayslipAllowance')
BEGIN
ALTER TABLE [dbo].[tblCompensation] ADD  CONSTRAINT [DF_tblCompensation_IsPayslipAllowance]  DEFAULT ((0)) FOR [IsPayslipAllowance]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCutoff]') AND c.name = N'Status')
BEGIN
ALTER TABLE [dbo].[tblCutoff] ADD  CONSTRAINT [DF__tblCutoff__Statu__61F08603]  DEFAULT ((0)) FOR [Status]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblCutoff]') AND c.name = N'CreatedDate')
BEGIN
ALTER TABLE [dbo].[tblCutoff] ADD  CONSTRAINT [DF__tblCutoff__Creat__62E4AA3C]  DEFAULT (sysdatetime()) FOR [CreatedDate]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]') AND c.name = N'TaxFlag')
BEGIN
ALTER TABLE [dbo].[tblDeduction] ADD  DEFAULT ((0)) FOR [TaxFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]') AND c.name = N'SSSFlag')
BEGIN
ALTER TABLE [dbo].[tblDeduction] ADD  DEFAULT ((0)) FOR [SSSFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]') AND c.name = N'PhilHealthFlag')
BEGIN
ALTER TABLE [dbo].[tblDeduction] ADD  DEFAULT ((0)) FOR [PhilHealthFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]') AND c.name = N'PagIbigFlag')
BEGIN
ALTER TABLE [dbo].[tblDeduction] ADD  DEFAULT ((0)) FOR [PagIbigFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblDeduction] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblDeduction] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]') AND c.name = N'IsEssential')
BEGIN
ALTER TABLE [dbo].[tblDeduction] ADD  DEFAULT ((0)) FOR [IsEssential]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]') AND c.name = N'InputUnit')
BEGIN
ALTER TABLE [dbo].[tblDeduction] ADD  CONSTRAINT [DF_tblDeduction_InputUnit]  DEFAULT ((3)) FOR [InputUnit]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDepartment]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblDepartment] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDepartment]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblDepartment] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDocumentCategory]') AND c.name = N'IsRequired')
BEGIN
ALTER TABLE [dbo].[tblDocumentCategory] ADD  CONSTRAINT [DF_tblDocumentCategory_IsRequired]  DEFAULT ((0)) FOR [IsRequired]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDocumentCategory]') AND c.name = N'SortOrder')
BEGIN
ALTER TABLE [dbo].[tblDocumentCategory] ADD  CONSTRAINT [DF_tblDocumentCategory_SortOrder]  DEFAULT ((0)) FOR [SortOrder]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDocumentCategory]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblDocumentCategory] ADD  CONSTRAINT [DF_tblDocumentCategory_IsActive]  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblDocumentCategory]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblDocumentCategory] ADD  CONSTRAINT [DF_tblDocumentCategory_CreatedAt]  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmailSettings]') AND c.name = N'SmtpPort')
BEGIN
ALTER TABLE [dbo].[tblEmailSettings] ADD  CONSTRAINT [DF_EmailSettings_SmtpPort]  DEFAULT ((587)) FOR [SmtpPort]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmailSettings]') AND c.name = N'UseSsl')
BEGIN
ALTER TABLE [dbo].[tblEmailSettings] ADD  CONSTRAINT [DF_EmailSettings_UseSsl]  DEFAULT ((1)) FOR [UseSsl]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployee]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblEmployee] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployee]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblEmployee] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployee]') AND c.name = N'IsDeleted')
BEGIN
ALTER TABLE [dbo].[tblEmployee] ADD  DEFAULT ((0)) FOR [IsDeleted]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeDocument]') AND c.name = N'FileSizeBytes')
BEGIN
ALTER TABLE [dbo].[tblEmployeeDocument] ADD  CONSTRAINT [DF_tblEmployeeDocument_Size]  DEFAULT ((0)) FOR [FileSizeBytes]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeDocument]') AND c.name = N'IsDeleted')
BEGIN
ALTER TABLE [dbo].[tblEmployeeDocument] ADD  CONSTRAINT [DF_tblEmployeeDocument_IsDeleted]  DEFAULT ((0)) FOR [IsDeleted]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeDocument]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblEmployeeDocument] ADD  CONSTRAINT [DF_tblEmployeeDocument_CreatedAt]  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]') AND c.name = N'DaysInYear')
BEGIN
ALTER TABLE [dbo].[tblEmployeeEarnings] ADD  CONSTRAINT [DF__tblEmploy__DaysI__656C112C]  DEFAULT ((365)) FOR [DaysInYear]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]') AND c.name = N'WorkHourPer')
BEGIN
ALTER TABLE [dbo].[tblEmployeeEarnings] ADD  CONSTRAINT [DF__tblEmploy__WorkH__66603565]  DEFAULT ((8.000)) FOR [WorkHourPer]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]') AND c.name = N'PayrollFlag')
BEGIN
ALTER TABLE [dbo].[tblEmployeeEarnings] ADD  CONSTRAINT [DF__tblEmploy__Payro__6754599E]  DEFAULT ((1)) FOR [PayrollFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]') AND c.name = N'MinimumWage')
BEGIN
ALTER TABLE [dbo].[tblEmployeeEarnings] ADD  CONSTRAINT [DF__tblEmploy__Minim__68487DD7]  DEFAULT ((0)) FOR [MinimumWage]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblEmployeeEarnings] ADD  CONSTRAINT [DF__tblEmploy__Creat__693CA210]  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblEmployeeEmployment] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]') AND c.name = N'Frequency')
BEGIN
ALTER TABLE [dbo].[tblEmployeeFixTxn] ADD  CONSTRAINT [DF_tblEmployeeFixTxn_Frequency]  DEFAULT ('Every Cycle') FOR [Frequency]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblEmployeeFixTxn] ADD  CONSTRAINT [DF_tblEmployeeFixTxn_IsActive]  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblEmployeeFixTxn] ADD  CONSTRAINT [DF_tblEmployeeFixTxn_CreatedAt]  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'InterestRate')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  DEFAULT ((0)) FOR [InterestRate]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'Terms')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  DEFAULT ((0)) FOR [Terms]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'PrincipalAmount')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  DEFAULT ((0)) FOR [PrincipalAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'InterestAmount')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  DEFAULT ((0)) FOR [InterestAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'TotalLoanAmount')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  DEFAULT ((0)) FOR [TotalLoanAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'PrincipalAmortization')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  DEFAULT ((0)) FOR [PrincipalAmortization]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'InterestAmortization')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  DEFAULT ((0)) FOR [InterestAmortization]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'TotalAmortization')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  DEFAULT ((0)) FOR [TotalAmortization]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'Status')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  DEFAULT ('Active') FOR [Status]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'RatePeriod')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  CONSTRAINT [DF_tblEmployeeLoan_RatePeriod]  DEFAULT ('Per Period') FOR [RatePeriod]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'AmortBasis')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  CONSTRAINT [DF_tblEmployeeLoan_AmortBasis]  DEFAULT ('Per Deduction') FOR [AmortBasis]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]') AND c.name = N'OffsetCredit')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoan] ADD  CONSTRAINT [DF_tblEmployeeLoan_OffsetCredit]  DEFAULT ((0)) FOR [OffsetCredit]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]') AND c.name = N'PrincipalDue')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoanSchedule] ADD  DEFAULT ((0)) FOR [PrincipalDue]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]') AND c.name = N'InterestDue')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoanSchedule] ADD  DEFAULT ((0)) FOR [InterestDue]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]') AND c.name = N'AmountDue')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoanSchedule] ADD  DEFAULT ((0)) FOR [AmountDue]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]') AND c.name = N'AmountPaid')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoanSchedule] ADD  DEFAULT ((0)) FOR [AmountPaid]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]') AND c.name = N'IsPaid')
BEGIN
ALTER TABLE [dbo].[tblEmployeeLoanSchedule] ADD  DEFAULT ((0)) FOR [IsPaid]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeMovement]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblEmployeeMovement] ADD  CONSTRAINT [DF_tblEmployeeMovement_CreatedAt]  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeStatutory]') AND c.name = N'PagIBIGVoluntary')
BEGIN
ALTER TABLE [dbo].[tblEmployeeStatutory] ADD  DEFAULT ((0.00)) FOR [PagIBIGVoluntary]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeStatutory]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblEmployeeStatutory] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'BonusCeiling')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_GeneralSettings_BonusCeiling]  DEFAULT ((0)) FOR [BonusCeiling]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'TotalDaysPerYear')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_GeneralSettings_TotalDaysPerYear]  DEFAULT ((365)) FOR [TotalDaysPerYear]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'WorkHourPerDay')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_GeneralSettings_WorkHourPerDay]  DEFAULT ((8.00)) FOR [WorkHourPerDay]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'AmountPrecision')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_GeneralSettings_AmountPrecision]  DEFAULT ((2)) FOR [AmountPrecision]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'PercentPrecision')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_GeneralSettings_PercentPrecision]  DEFAULT ((2)) FOR [PercentPrecision]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'SSSBasedOn')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_GeneralSettings_SSSBasedOn]  DEFAULT ('Progressive Earnings') FOR [SSSBasedOn]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'PhilHealthBasedOn')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_GeneralSettings_PhilHealthBasedOn]  DEFAULT ('Fixed Basic') FOR [PhilHealthBasedOn]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'DailyRateMonthlyFactor')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_tblGeneralSettings_DailyRateMonthlyFactor]  DEFAULT ((30)) FOR [DailyRateMonthlyFactor]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'ProbationMonths')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_tblGeneralSettings_ProbationMonths]  DEFAULT ((5)) FOR [ProbationMonths]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]') AND c.name = N'ContractMonths')
BEGIN
ALTER TABLE [dbo].[tblGeneralSettings] ADD  CONSTRAINT [DF_tblGeneralSettings_ContractMonths]  DEFAULT ((3)) FOR [ContractMonths]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND c.name = N'TaxFlag')
BEGIN
ALTER TABLE [dbo].[tblHoliday] ADD  DEFAULT ((0)) FOR [TaxFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND c.name = N'SSSFlag')
BEGIN
ALTER TABLE [dbo].[tblHoliday] ADD  DEFAULT ((0)) FOR [SSSFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND c.name = N'PhilHealthFlag')
BEGIN
ALTER TABLE [dbo].[tblHoliday] ADD  DEFAULT ((0)) FOR [PhilHealthFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND c.name = N'PagIbigFlag')
BEGIN
ALTER TABLE [dbo].[tblHoliday] ADD  DEFAULT ((0)) FOR [PagIbigFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND c.name = N'Rate')
BEGIN
ALTER TABLE [dbo].[tblHoliday] ADD  DEFAULT ((0)) FOR [Rate]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblHoliday] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblHoliday] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND c.name = N'IsEssential')
BEGIN
ALTER TABLE [dbo].[tblHoliday] ADD  DEFAULT ((0)) FOR [IsEssential]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]') AND c.name = N'InputUnit')
BEGIN
ALTER TABLE [dbo].[tblHoliday] ADD  CONSTRAINT [DF_tblHoliday_InputUnit]  DEFAULT ((2)) FOR [InputUnit]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHolidayGroup]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblHolidayGroup] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblHolidayGroup]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblHolidayGroup] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxDaily]') AND c.name = N'TaxPercentage')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxDaily] ADD  DEFAULT ((0)) FOR [TaxPercentage]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxDaily]') AND c.name = N'FixTaxAmount')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxDaily] ADD  DEFAULT ((0)) FOR [FixTaxAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxDaily]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxDaily] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxDaily]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxDaily] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxMonthly]') AND c.name = N'TaxPercentage')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxMonthly] ADD  DEFAULT ((0)) FOR [TaxPercentage]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxMonthly]') AND c.name = N'FixTaxAmount')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxMonthly] ADD  DEFAULT ((0)) FOR [FixTaxAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxMonthly]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxMonthly] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxMonthly]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxMonthly] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxSemiMonthly]') AND c.name = N'TaxPercentage')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxSemiMonthly] ADD  DEFAULT ((0)) FOR [TaxPercentage]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxSemiMonthly]') AND c.name = N'FixTaxAmount')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxSemiMonthly] ADD  DEFAULT ((0)) FOR [FixTaxAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxSemiMonthly]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxSemiMonthly] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxSemiMonthly]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxSemiMonthly] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxWeekly]') AND c.name = N'TaxPercentage')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxWeekly] ADD  DEFAULT ((0)) FOR [TaxPercentage]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxWeekly]') AND c.name = N'FixTaxAmount')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxWeekly] ADD  DEFAULT ((0)) FOR [FixTaxAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxWeekly]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxWeekly] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxWeekly]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxWeekly] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxYearly]') AND c.name = N'TaxPercentage')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxYearly] ADD  DEFAULT ((0)) FOR [TaxPercentage]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxYearly]') AND c.name = N'FixTaxAmount')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxYearly] ADD  DEFAULT ((0)) FOR [FixTaxAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxYearly]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxYearly] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblIncomeTaxYearly]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblIncomeTaxYearly] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblJobClass]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblJobClass] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblJobClass]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblJobClass] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveGroup]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblLeaveGroup] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveGroup]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblLeaveGroup] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRule]') AND c.name = N'HolidayIncluded')
BEGIN
ALTER TABLE [dbo].[tblLeaveRule] ADD  DEFAULT ((0)) FOR [HolidayIncluded]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRule]') AND c.name = N'RequireAttachment')
BEGIN
ALTER TABLE [dbo].[tblLeaveRule] ADD  DEFAULT ((0)) FOR [RequireAttachment]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRule]') AND c.name = N'Monetize')
BEGIN
ALTER TABLE [dbo].[tblLeaveRule] ADD  DEFAULT ((0)) FOR [Monetize]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRule]') AND c.name = N'ShowEntitlement')
BEGIN
ALTER TABLE [dbo].[tblLeaveRule] ADD  DEFAULT ((1)) FOR [ShowEntitlement]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRule]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblLeaveRule] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRuleBracket]') AND c.name = N'Entitlement')
BEGIN
ALTER TABLE [dbo].[tblLeaveRuleBracket] ADD  DEFAULT ((0)) FOR [Entitlement]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRuleBracket]') AND c.name = N'AnniversaryCredit')
BEGIN
ALTER TABLE [dbo].[tblLeaveRuleBracket] ADD  DEFAULT ((0)) FOR [AnniversaryCredit]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRuleBracket]') AND c.name = N'Prorate')
BEGIN
ALTER TABLE [dbo].[tblLeaveRuleBracket] ADD  DEFAULT ((0)) FOR [Prorate]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRuleBracket]') AND c.name = N'ForfeitOnMonth')
BEGIN
ALTER TABLE [dbo].[tblLeaveRuleBracket] ADD  DEFAULT ((0)) FOR [ForfeitOnMonth]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRuleBracket]') AND c.name = N'BF')
BEGIN
ALTER TABLE [dbo].[tblLeaveRuleBracket] ADD  DEFAULT ((0)) FOR [BF]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRuleBracket]') AND c.name = N'BFMax')
BEGIN
ALTER TABLE [dbo].[tblLeaveRuleBracket] ADD  DEFAULT ((0)) FOR [BFMax]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveType]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblLeaveType] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLoan]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblLoan] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblLoan]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblLoan] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblMinimumWage]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblMinimumWage] ADD  CONSTRAINT [DF_tblMinimumWage_CreatedAt]  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblModules]') AND c.name = N'SortOrder')
BEGIN
ALTER TABLE [dbo].[tblModules] ADD  CONSTRAINT [DF__tblModule__Displ__37703C52]  DEFAULT ((0)) FOR [SortOrder]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblModules]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblModules] ADD  CONSTRAINT [DF__tblModule__IsAct__3864608B]  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND c.name = N'TaxFlag')
BEGIN
ALTER TABLE [dbo].[tblOvertime] ADD  DEFAULT ((0)) FOR [TaxFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND c.name = N'SSSFlag')
BEGIN
ALTER TABLE [dbo].[tblOvertime] ADD  DEFAULT ((0)) FOR [SSSFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND c.name = N'PhilHealthFlag')
BEGIN
ALTER TABLE [dbo].[tblOvertime] ADD  DEFAULT ((0)) FOR [PhilHealthFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND c.name = N'PagIbigFlag')
BEGIN
ALTER TABLE [dbo].[tblOvertime] ADD  DEFAULT ((0)) FOR [PagIbigFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND c.name = N'Rate')
BEGIN
ALTER TABLE [dbo].[tblOvertime] ADD  DEFAULT ((0)) FOR [Rate]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblOvertime] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblOvertime] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND c.name = N'IsEssential')
BEGIN
ALTER TABLE [dbo].[tblOvertime] ADD  DEFAULT ((0)) FOR [IsEssential]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]') AND c.name = N'InputUnit')
BEGIN
ALTER TABLE [dbo].[tblOvertime] ADD  CONSTRAINT [DF_tblOvertime_InputUnit]  DEFAULT ((0)) FOR [InputUnit]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayCycle]') AND c.name = N'RateBasis')
BEGIN
ALTER TABLE [dbo].[tblPayCycle] ADD  CONSTRAINT [DF_tblPayCycle_RateBasis]  DEFAULT ((0)) FOR [RateBasis]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayCycle]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblPayCycle] ADD  CONSTRAINT [DF_tblPayCycle_IsActive]  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollExportLog]') AND c.name = N'IsCombined')
BEGIN
ALTER TABLE [dbo].[tblPayrollExportLog] ADD  CONSTRAINT [DF_tblPayrollExportLog_IsCombined]  DEFAULT ((0)) FOR [IsCombined]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollExportLog]') AND c.name = N'ExportedDate')
BEGIN
ALTER TABLE [dbo].[tblPayrollExportLog] ADD  CONSTRAINT [DF_tblPayrollExportLog_ExportedDate]  DEFAULT (sysdatetime()) FOR [ExportedDate]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollInputTxn]') AND c.name = N'Qty')
BEGIN
ALTER TABLE [dbo].[tblPayrollInputTxn] ADD  CONSTRAINT [DF__tblPayrollI__Qty__7226EDCC]  DEFAULT ((0)) FOR [Qty]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollInputTxn]') AND c.name = N'Rate')
BEGIN
ALTER TABLE [dbo].[tblPayrollInputTxn] ADD  CONSTRAINT [DF__tblPayroll__Rate__731B1205]  DEFAULT ((0)) FOR [Rate]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollInputTxn]') AND c.name = N'TxnSrc')
BEGIN
ALTER TABLE [dbo].[tblPayrollInputTxn] ADD  CONSTRAINT [DF__tblPayrol__TxnSr__740F363E]  DEFAULT ('PIE') FOR [TxnSrc]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'RateBasis')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_RateBasis]  DEFAULT ((0)) FOR [RateBasis]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'IsMinimumWage')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_MinWage]  DEFAULT ((0)) FOR [IsMinimumWage]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'BasicPay')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_BasicPay]  DEFAULT ((0)) FOR [BasicPay]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'GrossPay')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_GrossPay]  DEFAULT ((0)) FOR [GrossPay]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'TaxGross')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_TaxGross]  DEFAULT ((0)) FOR [TaxGross]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'SSSBase')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_SSSBase]  DEFAULT ((0)) FOR [SSSBase]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'PhilHealthBase')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_PHBase]  DEFAULT ((0)) FOR [PhilHealthBase]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'PagIbigBase')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_PIBase]  DEFAULT ((0)) FOR [PagIbigBase]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'SSSLookupBase')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_SSSLookup]  DEFAULT ((0)) FOR [SSSLookupBase]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'PhilHealthLookupBase')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_PHLookup]  DEFAULT ((0)) FOR [PhilHealthLookupBase]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'PagIbigLookupBase')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_PILookup]  DEFAULT ((0)) FOR [PagIbigLookupBase]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'SSSEE')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_SSSEE]  DEFAULT ((0)) FOR [SSSEE]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'SSSMPFEE')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_SSSMPFEE]  DEFAULT ((0)) FOR [SSSMPFEE]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'PhilHealthEE')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_PHEE]  DEFAULT ((0)) FOR [PhilHealthEE]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'PagIbigEE')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_PIEE]  DEFAULT ((0)) FOR [PagIbigEE]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'SSSER')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_SSSER]  DEFAULT ((0)) FOR [SSSER]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'SSSMPFER')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_SSSMPFER]  DEFAULT ((0)) FOR [SSSMPFER]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'ECC')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_ECC]  DEFAULT ((0)) FOR [ECC]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'PhilHealthER')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_PHER]  DEFAULT ((0)) FOR [PhilHealthER]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'PagIbigER')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_PIER]  DEFAULT ((0)) FOR [PagIbigER]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'TaxableIncome')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_Taxable]  DEFAULT ((0)) FOR [TaxableIncome]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'WithholdingTax')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_Tax]  DEFAULT ((0)) FOR [WithholdingTax]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'LoanDeduction')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_Loan]  DEFAULT ((0)) FOR [LoanDeduction]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'OtherDeduction')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_Other]  DEFAULT ((0)) FOR [OtherDeduction]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'TotalDeduction')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_TotalDed]  DEFAULT ((0)) FOR [TotalDeduction]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'NetPay')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_Net]  DEFAULT ((0)) FOR [NetPay]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'HasWarnings')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_HasWarn]  DEFAULT ((0)) FOR [HasWarnings]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]') AND c.name = N'ProcessedDate')
BEGIN
ALTER TABLE [dbo].[tblPayrollResult] ADD  CONSTRAINT [DF_tblPayrollResult_ProcDate]  DEFAULT (sysdatetime()) FOR [ProcessedDate]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultBracket]') AND c.name = N'BasisAmount')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultBracket] ADD  CONSTRAINT [DF_tblPayrollResultBracket_Basis]  DEFAULT ((0)) FOR [BasisAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultBracket]') AND c.name = N'SalaryFrom')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultBracket] ADD  CONSTRAINT [DF_tblPayrollResultBracket_From]  DEFAULT ((0)) FOR [SalaryFrom]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultBracket]') AND c.name = N'SalaryTo')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultBracket] ADD  CONSTRAINT [DF_tblPayrollResultBracket_To]  DEFAULT ((0)) FOR [SalaryTo]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND c.name = N'Qty')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultLine] ADD  CONSTRAINT [DF_tblPayrollResultLine_Qty]  DEFAULT ((0)) FOR [Qty]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND c.name = N'RateUsed')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultLine] ADD  CONSTRAINT [DF_tblPayrollResultLine_Rate]  DEFAULT ((0)) FOR [RateUsed]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND c.name = N'Amount')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultLine] ADD  CONSTRAINT [DF_tblPayrollResultLine_Amount]  DEFAULT ((0)) FOR [Amount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND c.name = N'TaxFlag')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultLine] ADD  CONSTRAINT [DF_tblPayrollResultLine_Tax]  DEFAULT ((0)) FOR [TaxFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND c.name = N'SSSFlag')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultLine] ADD  CONSTRAINT [DF_tblPayrollResultLine_SSS]  DEFAULT ((0)) FOR [SSSFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND c.name = N'PhilHealthFlag')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultLine] ADD  CONSTRAINT [DF_tblPayrollResultLine_PH]  DEFAULT ((0)) FOR [PhilHealthFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]') AND c.name = N'PagIbigFlag')
BEGIN
ALTER TABLE [dbo].[tblPayrollResultLine] ADD  CONSTRAINT [DF_tblPayrollResultLine_PI]  DEFAULT ((0)) FOR [PagIbigFlag]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayslipEmailLog]') AND c.name = N'IncludeAllowance')
BEGIN
ALTER TABLE [dbo].[tblPayslipEmailLog] ADD  CONSTRAINT [DF_tblPayslipEmailLog_IncAllow]  DEFAULT ((1)) FOR [IncludeAllowance]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPayslipEmailLog]') AND c.name = N'SentDate')
BEGIN
ALTER TABLE [dbo].[tblPayslipEmailLog] ADD  CONSTRAINT [DF_tblPayslipEmailLog_SentDate]  DEFAULT (sysdatetime()) FOR [SentDate]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPosition]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblPosition] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblPosition]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblPosition] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblScheduleGroup]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblScheduleGroup] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblScheduleGroup]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblScheduleGroup] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND c.name = N'EEShare')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPagIbig] ADD  DEFAULT ((0)) FOR [EEShare]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND c.name = N'EEContriType')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPagIbig] ADD  DEFAULT ('Amount') FOR [EEContriType]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND c.name = N'ERShare')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPagIbig] ADD  DEFAULT ((0)) FOR [ERShare]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND c.name = N'ERContriType')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPagIbig] ADD  DEFAULT ('Amount') FOR [ERContriType]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND c.name = N'ECCAmount')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPagIbig] ADD  DEFAULT ((0)) FOR [ECCAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND c.name = N'EEMPF')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPagIbig] ADD  DEFAULT ((0)) FOR [EEMPF]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND c.name = N'ERMPF')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPagIbig] ADD  DEFAULT ((0)) FOR [ERMPF]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPagIbig] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPagIbig]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPagIbig] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND c.name = N'EEShare')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPhilHealth] ADD  DEFAULT ((0)) FOR [EEShare]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND c.name = N'EEContriType')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPhilHealth] ADD  DEFAULT ('Amount') FOR [EEContriType]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND c.name = N'ERShare')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPhilHealth] ADD  DEFAULT ((0)) FOR [ERShare]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND c.name = N'ERContriType')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPhilHealth] ADD  DEFAULT ('Amount') FOR [ERContriType]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND c.name = N'ECCAmount')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPhilHealth] ADD  DEFAULT ((0)) FOR [ECCAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND c.name = N'EEMPF')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPhilHealth] ADD  DEFAULT ((0)) FOR [EEMPF]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND c.name = N'ERMPF')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPhilHealth] ADD  DEFAULT ((0)) FOR [ERMPF]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPhilHealth] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutoryPhilHealth]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblStatutoryPhilHealth] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySchedule]') AND c.name = N'SharePercent')
BEGIN
ALTER TABLE [dbo].[tblStatutorySchedule] ADD  CONSTRAINT [DF_tblStatutorySchedule_Share]  DEFAULT ((0)) FOR [SharePercent]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySchedule]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblStatutorySchedule] ADD  CONSTRAINT [DF_tblStatutorySchedule_CreatedAt]  DEFAULT (sysdatetime()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND c.name = N'EEShare')
BEGIN
ALTER TABLE [dbo].[tblStatutorySSS] ADD  DEFAULT ((0)) FOR [EEShare]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND c.name = N'EEContriType')
BEGIN
ALTER TABLE [dbo].[tblStatutorySSS] ADD  DEFAULT ('Amount') FOR [EEContriType]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND c.name = N'ERShare')
BEGIN
ALTER TABLE [dbo].[tblStatutorySSS] ADD  DEFAULT ((0)) FOR [ERShare]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND c.name = N'ERContriType')
BEGIN
ALTER TABLE [dbo].[tblStatutorySSS] ADD  DEFAULT ('Amount') FOR [ERContriType]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND c.name = N'ECCAmount')
BEGIN
ALTER TABLE [dbo].[tblStatutorySSS] ADD  DEFAULT ((0)) FOR [ECCAmount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND c.name = N'EEMPF')
BEGIN
ALTER TABLE [dbo].[tblStatutorySSS] ADD  DEFAULT ((0)) FOR [EEMPF]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND c.name = N'ERMPF')
BEGIN
ALTER TABLE [dbo].[tblStatutorySSS] ADD  DEFAULT ((0)) FOR [ERMPF]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblStatutorySSS] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySSS]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblStatutorySSS] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblUserModuleAccess]') AND c.name = N'CanView')
BEGIN
ALTER TABLE [dbo].[tblUserModuleAccess] ADD  DEFAULT ((1)) FOR [CanView]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblUserModuleAccess]') AND c.name = N'CanEdit')
BEGIN
ALTER TABLE [dbo].[tblUserModuleAccess] ADD  DEFAULT ((0)) FOR [CanEdit]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblUserModuleAccess]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblUserModuleAccess] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblUsers]') AND c.name = N'IsAdmin')
BEGIN
ALTER TABLE [dbo].[tblUsers] ADD  DEFAULT ((0)) FOR [IsAdmin]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblUsers]') AND c.name = N'IsActive')
BEGIN
ALTER TABLE [dbo].[tblUsers] ADD  DEFAULT ((1)) FOR [IsActive]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblUsers]') AND c.name = N'IsDeleted')
BEGIN
ALTER TABLE [dbo].[tblUsers] ADD  DEFAULT ((0)) FOR [IsDeleted]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblUsers]') AND c.name = N'FailedLoginCount')
BEGIN
ALTER TABLE [dbo].[tblUsers] ADD  DEFAULT ((0)) FOR [FailedLoginCount]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblUsers]') AND c.name = N'CreatedAt')
BEGIN
ALTER TABLE [dbo].[tblUsers] ADD  DEFAULT (getdate()) FOR [CreatedAt]
END
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints dc JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
               WHERE dc.parent_object_id = OBJECT_ID(N'[dbo].[tblUsers]') AND c.name = N'MustChangePassword')
BEGIN
ALTER TABLE [dbo].[tblUsers] ADD  DEFAULT ((0)) FOR [MustChangePassword]
END
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompany_ContactPerson]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompany]'))
ALTER TABLE [dbo].[tblCompany]  WITH CHECK ADD  CONSTRAINT [FK_tblCompany_ContactPerson] FOREIGN KEY([ContactPersonRecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompany_ContactPerson]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompany]'))
ALTER TABLE [dbo].[tblCompany] CHECK CONSTRAINT [FK_tblCompany_ContactPerson]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyAgencyRegistration_ContactPerson]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyAgencyRegistration]'))
ALTER TABLE [dbo].[tblCompanyAgencyRegistration]  WITH CHECK ADD  CONSTRAINT [FK_tblCompanyAgencyRegistration_ContactPerson] FOREIGN KEY([ContactPersonRecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyAgencyRegistration_ContactPerson]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyAgencyRegistration]'))
ALTER TABLE [dbo].[tblCompanyAgencyRegistration] CHECK CONSTRAINT [FK_tblCompanyAgencyRegistration_ContactPerson]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyAgencyRegistration_PIC1]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyAgencyRegistration]'))
ALTER TABLE [dbo].[tblCompanyAgencyRegistration]  WITH CHECK ADD  CONSTRAINT [FK_tblCompanyAgencyRegistration_PIC1] FOREIGN KEY([PersonInCharge1RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyAgencyRegistration_PIC1]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyAgencyRegistration]'))
ALTER TABLE [dbo].[tblCompanyAgencyRegistration] CHECK CONSTRAINT [FK_tblCompanyAgencyRegistration_PIC1]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyAgencyRegistration_PIC2]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyAgencyRegistration]'))
ALTER TABLE [dbo].[tblCompanyAgencyRegistration]  WITH CHECK ADD  CONSTRAINT [FK_tblCompanyAgencyRegistration_PIC2] FOREIGN KEY([PersonInCharge2RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyAgencyRegistration_PIC2]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyAgencyRegistration]'))
ALTER TABLE [dbo].[tblCompanyAgencyRegistration] CHECK CONSTRAINT [FK_tblCompanyAgencyRegistration_PIC2]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyBank_ContactPerson]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyBank]'))
ALTER TABLE [dbo].[tblCompanyBank]  WITH CHECK ADD  CONSTRAINT [FK_tblCompanyBank_ContactPerson] FOREIGN KEY([ContactPersonRecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyBank_ContactPerson]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyBank]'))
ALTER TABLE [dbo].[tblCompanyBank] CHECK CONSTRAINT [FK_tblCompanyBank_ContactPerson]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyBank_PIC1]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyBank]'))
ALTER TABLE [dbo].[tblCompanyBank]  WITH CHECK ADD  CONSTRAINT [FK_tblCompanyBank_PIC1] FOREIGN KEY([PersonInCharge1RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyBank_PIC1]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyBank]'))
ALTER TABLE [dbo].[tblCompanyBank] CHECK CONSTRAINT [FK_tblCompanyBank_PIC1]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyBank_PIC2]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyBank]'))
ALTER TABLE [dbo].[tblCompanyBank]  WITH CHECK ADD  CONSTRAINT [FK_tblCompanyBank_PIC2] FOREIGN KEY([PersonInCharge2RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblCompanyBank_PIC2]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompanyBank]'))
ALTER TABLE [dbo].[tblCompanyBank] CHECK CONSTRAINT [FK_tblCompanyBank_PIC2]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeDocument_tblDocumentCategory]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeDocument]'))
ALTER TABLE [dbo].[tblEmployeeDocument]  WITH CHECK ADD  CONSTRAINT [FK_tblEmployeeDocument_tblDocumentCategory] FOREIGN KEY([CategoryId])
REFERENCES [dbo].[tblDocumentCategory] ([CategoryId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeDocument_tblDocumentCategory]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeDocument]'))
ALTER TABLE [dbo].[tblEmployeeDocument] CHECK CONSTRAINT [FK_tblEmployeeDocument_tblDocumentCategory]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeDocument_tblEmployee]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeDocument]'))
ALTER TABLE [dbo].[tblEmployeeDocument]  WITH CHECK ADD  CONSTRAINT [FK_tblEmployeeDocument_tblEmployee] FOREIGN KEY([RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeDocument_tblEmployee]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeDocument]'))
ALTER TABLE [dbo].[tblEmployeeDocument] CHECK CONSTRAINT [FK_tblEmployeeDocument_tblEmployee]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK__tblEmploy__BankI__4C6B5938]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]'))
ALTER TABLE [dbo].[tblEmployeeEarnings]  WITH CHECK ADD  CONSTRAINT [FK__tblEmploy__BankI__4C6B5938] FOREIGN KEY([BankId])
REFERENCES [dbo].[tblBank] ([BankId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK__tblEmploy__BankI__4C6B5938]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]'))
ALTER TABLE [dbo].[tblEmployeeEarnings] CHECK CONSTRAINT [FK__tblEmploy__BankI__4C6B5938]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK__tblEmploy__Recor__6477ECF3]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]'))
ALTER TABLE [dbo].[tblEmployeeEarnings]  WITH CHECK ADD  CONSTRAINT [FK__tblEmploy__Recor__6477ECF3] FOREIGN KEY([RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK__tblEmploy__Recor__6477ECF3]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEarnings]'))
ALTER TABLE [dbo].[tblEmployeeEarnings] CHECK CONSTRAINT [FK__tblEmploy__Recor__6477ECF3]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'BranchId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([BranchId])
REFERENCES [dbo].[tblBranch] ([BranchId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'CategoryId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([CategoryId])
REFERENCES [dbo].[tblCategoryCode] ([CategoryId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'DepartmentId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([DepartmentId])
REFERENCES [dbo].[tblDepartment] ([DepartmentId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'HolidayGroupId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([HolidayGroupId])
REFERENCES [dbo].[tblHolidayGroup] ([HolidayGroupId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'JobClassId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([JobClassId])
REFERENCES [dbo].[tblJobClass] ([JobClassId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'LeaveGroupId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([LeaveGroupId])
REFERENCES [dbo].[tblLeaveGroup] ([LeaveGroupId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'PositionId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([PositionId])
REFERENCES [dbo].[tblPosition] ([PositionId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'RecordId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'ScheduleGroupId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([ScheduleGroupId])
REFERENCES [dbo].[tblScheduleGroup] ([ScheduleGroupId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeEmployment]') AND c.name = N'SuperiorRecordId')
ALTER TABLE [dbo].[tblEmployeeEmployment]  WITH CHECK ADD FOREIGN KEY([SuperiorRecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeFixTxn_tblEmployee]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn]  WITH CHECK ADD  CONSTRAINT [FK_tblEmployeeFixTxn_tblEmployee] FOREIGN KEY([RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeFixTxn_tblEmployee]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn] CHECK CONSTRAINT [FK_tblEmployeeFixTxn_tblEmployee]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeLoan_OffsetByLoan]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]'))
ALTER TABLE [dbo].[tblEmployeeLoan]  WITH CHECK ADD  CONSTRAINT [FK_tblEmployeeLoan_OffsetByLoan] FOREIGN KEY([OffsetByLoanId])
REFERENCES [dbo].[tblEmployeeLoan] ([EmployeeLoanId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeLoan_OffsetByLoan]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoan]'))
ALTER TABLE [dbo].[tblEmployeeLoan] CHECK CONSTRAINT [FK_tblEmployeeLoan_OffsetByLoan]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeLoanSchedule_Loan]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]'))
ALTER TABLE [dbo].[tblEmployeeLoanSchedule]  WITH CHECK ADD  CONSTRAINT [FK_tblEmployeeLoanSchedule_Loan] FOREIGN KEY([EmployeeLoanId])
REFERENCES [dbo].[tblEmployeeLoan] ([EmployeeLoanId])
ON DELETE CASCADE
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeLoanSchedule_Loan]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeLoanSchedule]'))
ALTER TABLE [dbo].[tblEmployeeLoanSchedule] CHECK CONSTRAINT [FK_tblEmployeeLoanSchedule_Loan]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeMovement_tblEmployee]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeMovement]'))
ALTER TABLE [dbo].[tblEmployeeMovement]  WITH CHECK ADD  CONSTRAINT [FK_tblEmployeeMovement_tblEmployee] FOREIGN KEY([RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblEmployeeMovement_tblEmployee]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeMovement]'))
ALTER TABLE [dbo].[tblEmployeeMovement] CHECK CONSTRAINT [FK_tblEmployeeMovement_tblEmployee]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeStatutory]') AND c.name = N'RecordId')
ALTER TABLE [dbo].[tblEmployeeStatutory]  WITH CHECK ADD FOREIGN KEY([RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_AbsentCode]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings]  WITH CHECK ADD  CONSTRAINT [FK_GeneralSettings_AbsentCode] FOREIGN KEY([AbsentCodeId])
REFERENCES [dbo].[tblDeduction] ([DeductionId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_AbsentCode]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings] CHECK CONSTRAINT [FK_GeneralSettings_AbsentCode]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_BasicSalaryCodeMinus]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings]  WITH CHECK ADD  CONSTRAINT [FK_GeneralSettings_BasicSalaryCodeMinus] FOREIGN KEY([BasicSalaryCodeMinusId])
REFERENCES [dbo].[tblDeduction] ([DeductionId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_BasicSalaryCodeMinus]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings] CHECK CONSTRAINT [FK_GeneralSettings_BasicSalaryCodeMinus]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_BasicSalaryCodePlus]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings]  WITH CHECK ADD  CONSTRAINT [FK_GeneralSettings_BasicSalaryCodePlus] FOREIGN KEY([BasicSalaryCodePlusId])
REFERENCES [dbo].[tblCompensation] ([CompensationId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_BasicSalaryCodePlus]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings] CHECK CONSTRAINT [FK_GeneralSettings_BasicSalaryCodePlus]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_EarlyOutCode]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings]  WITH CHECK ADD  CONSTRAINT [FK_GeneralSettings_EarlyOutCode] FOREIGN KEY([EarlyOutCodeId])
REFERENCES [dbo].[tblDeduction] ([DeductionId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_EarlyOutCode]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings] CHECK CONSTRAINT [FK_GeneralSettings_EarlyOutCode]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_LateInCode]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings]  WITH CHECK ADD  CONSTRAINT [FK_GeneralSettings_LateInCode] FOREIGN KEY([LateInCodeId])
REFERENCES [dbo].[tblDeduction] ([DeductionId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_GeneralSettings_LateInCode]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblGeneralSettings]'))
ALTER TABLE [dbo].[tblGeneralSettings] CHECK CONSTRAINT [FK_GeneralSettings_LateInCode]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRule]') AND c.name = N'LeaveGroupId')
ALTER TABLE [dbo].[tblLeaveRule]  WITH CHECK ADD FOREIGN KEY([LeaveGroupId])
REFERENCES [dbo].[tblLeaveGroup] ([LeaveGroupId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRule]') AND c.name = N'LeaveTypeId')
ALTER TABLE [dbo].[tblLeaveRule]  WITH CHECK ADD FOREIGN KEY([LeaveTypeId])
REFERENCES [dbo].[tblLeaveType] ([LeaveTypeId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblLeaveRuleBracket]') AND c.name = N'LeaveRuleId')
ALTER TABLE [dbo].[tblLeaveRuleBracket]  WITH CHECK ADD FOREIGN KEY([LeaveRuleId])
REFERENCES [dbo].[tblLeaveRule] ([LeaveRuleId])
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayCyclePeriod_PayCycle]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCyclePeriod]'))
ALTER TABLE [dbo].[tblPayCyclePeriod]  WITH CHECK ADD  CONSTRAINT [FK_tblPayCyclePeriod_PayCycle] FOREIGN KEY([PayCycleId])
REFERENCES [dbo].[tblPayCycle] ([PayCycleId])
ON DELETE CASCADE
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayCyclePeriod_PayCycle]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCyclePeriod]'))
ALTER TABLE [dbo].[tblPayCyclePeriod] CHECK CONSTRAINT [FK_tblPayCyclePeriod_PayCycle]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayrollExportLog_Cutoff]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollExportLog]'))
ALTER TABLE [dbo].[tblPayrollExportLog]  WITH CHECK ADD  CONSTRAINT [FK_tblPayrollExportLog_Cutoff] FOREIGN KEY([CutoffID])
REFERENCES [dbo].[tblCutoff] ([CutoffID])
ON DELETE CASCADE
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayrollExportLog_Cutoff]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollExportLog]'))
ALTER TABLE [dbo].[tblPayrollExportLog] CHECK CONSTRAINT [FK_tblPayrollExportLog_Cutoff]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_PayrollInputTxn_Cutoff]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollInputTxn]'))
ALTER TABLE [dbo].[tblPayrollInputTxn]  WITH CHECK ADD  CONSTRAINT [FK_PayrollInputTxn_Cutoff] FOREIGN KEY([CutoffID])
REFERENCES [dbo].[tblCutoff] ([CutoffID])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_PayrollInputTxn_Cutoff]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollInputTxn]'))
ALTER TABLE [dbo].[tblPayrollInputTxn] CHECK CONSTRAINT [FK_PayrollInputTxn_Cutoff]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_PayrollInputTxn_Employee]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollInputTxn]'))
ALTER TABLE [dbo].[tblPayrollInputTxn]  WITH CHECK ADD  CONSTRAINT [FK_PayrollInputTxn_Employee] FOREIGN KEY([RecordId])
REFERENCES [dbo].[tblEmployee] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_PayrollInputTxn_Employee]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollInputTxn]'))
ALTER TABLE [dbo].[tblPayrollInputTxn] CHECK CONSTRAINT [FK_PayrollInputTxn_Employee]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayrollResult_tblCutoff]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]'))
ALTER TABLE [dbo].[tblPayrollResult]  WITH CHECK ADD  CONSTRAINT [FK_tblPayrollResult_tblCutoff] FOREIGN KEY([CutoffID])
REFERENCES [dbo].[tblCutoff] ([CutoffID])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayrollResult_tblCutoff]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResult]'))
ALTER TABLE [dbo].[tblPayrollResult] CHECK CONSTRAINT [FK_tblPayrollResult_tblCutoff]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayrollResultBracket_Result]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultBracket]'))
ALTER TABLE [dbo].[tblPayrollResultBracket]  WITH CHECK ADD  CONSTRAINT [FK_tblPayrollResultBracket_Result] FOREIGN KEY([ResultId])
REFERENCES [dbo].[tblPayrollResult] ([ResultId])
ON DELETE CASCADE
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayrollResultBracket_Result]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultBracket]'))
ALTER TABLE [dbo].[tblPayrollResultBracket] CHECK CONSTRAINT [FK_tblPayrollResultBracket_Result]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayrollResultLine_Result]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]'))
ALTER TABLE [dbo].[tblPayrollResultLine]  WITH CHECK ADD  CONSTRAINT [FK_tblPayrollResultLine_Result] FOREIGN KEY([ResultId])
REFERENCES [dbo].[tblPayrollResult] ([ResultId])
ON DELETE CASCADE
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayrollResultLine_Result]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayrollResultLine]'))
ALTER TABLE [dbo].[tblPayrollResultLine] CHECK CONSTRAINT [FK_tblPayrollResultLine_Result]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayslipEmailLog_Cutoff]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayslipEmailLog]'))
ALTER TABLE [dbo].[tblPayslipEmailLog]  WITH CHECK ADD  CONSTRAINT [FK_tblPayslipEmailLog_Cutoff] FOREIGN KEY([CutoffID])
REFERENCES [dbo].[tblCutoff] ([CutoffID])
ON DELETE CASCADE
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK_tblPayslipEmailLog_Cutoff]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayslipEmailLog]'))
ALTER TABLE [dbo].[tblPayslipEmailLog] CHECK CONSTRAINT [FK_tblPayslipEmailLog_Cutoff]
GO
IF NOT EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK__tblUserMo__Modul__3F115E1A]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblUserModuleAccess]'))
ALTER TABLE [dbo].[tblUserModuleAccess]  WITH CHECK ADD  CONSTRAINT [FK__tblUserMo__Modul__3F115E1A] FOREIGN KEY([ModuleId])
REFERENCES [dbo].[tblModules] ([RecordId])
GO
IF  EXISTS (SELECT * FROM sys.foreign_keys WHERE object_id = OBJECT_ID(N'[dbo].[FK__tblUserMo__Modul__3F115E1A]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblUserModuleAccess]'))
ALTER TABLE [dbo].[tblUserModuleAccess] CHECK CONSTRAINT [FK__tblUserMo__Modul__3F115E1A]
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblUserModuleAccess]') AND c.name = N'UserId')
ALTER TABLE [dbo].[tblUserModuleAccess]  WITH CHECK ADD FOREIGN KEY([UserId])
REFERENCES [dbo].[tblUsers] ([RecordId])
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_key_columns fkc JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
               WHERE fkc.parent_object_id = OBJECT_ID(N'[dbo].[tblUsers]') AND c.name = N'EmployeeNo')
ALTER TABLE [dbo].[tblUsers]  WITH CHECK ADD FOREIGN KEY([EmployeeNo])
REFERENCES [dbo].[tblEmployee] ([EmployeeNo])
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblBonus_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]'))
ALTER TABLE [dbo].[tblBonus]  WITH CHECK ADD  CONSTRAINT [CK_tblBonus_InputUnit] CHECK  (([InputUnit]>=(0) AND [InputUnit]<=(3)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblBonus_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblBonus]'))
ALTER TABLE [dbo].[tblBonus] CHECK CONSTRAINT [CK_tblBonus_InputUnit]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblCompensation_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]'))
ALTER TABLE [dbo].[tblCompensation]  WITH CHECK ADD  CONSTRAINT [CK_tblCompensation_InputUnit] CHECK  (([InputUnit]>=(0) AND [InputUnit]<=(3)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblCompensation_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblCompensation]'))
ALTER TABLE [dbo].[tblCompensation] CHECK CONSTRAINT [CK_tblCompensation_InputUnit]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblDeduction_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]'))
ALTER TABLE [dbo].[tblDeduction]  WITH CHECK ADD  CONSTRAINT [CK_tblDeduction_InputUnit] CHECK  (([InputUnit]>=(0) AND [InputUnit]<=(3)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblDeduction_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblDeduction]'))
ALTER TABLE [dbo].[tblDeduction] CHECK CONSTRAINT [CK_tblDeduction_InputUnit]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_Amount]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn]  WITH CHECK ADD  CONSTRAINT [CK_tblEmployeeFixTxn_Amount] CHECK  (([Amount]>(0)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_Amount]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn] CHECK CONSTRAINT [CK_tblEmployeeFixTxn_Amount]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_Category]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn]  WITH CHECK ADD  CONSTRAINT [CK_tblEmployeeFixTxn_Category] CHECK  (([TxnCategory]='DEDUCTION' OR [TxnCategory]='BONUS' OR [TxnCategory]='COMPENSATION'))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_Category]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn] CHECK CONSTRAINT [CK_tblEmployeeFixTxn_Category]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_End]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn]  WITH CHECK ADD  CONSTRAINT [CK_tblEmployeeFixTxn_End] CHECK  (([EndYear] IS NULL AND [EndMonth] IS NULL OR [EndYear] IS NOT NULL AND ([EndMonth]>=(1) AND [EndMonth]<=(12)) AND ([EndYear]*(100)+[EndMonth])>=([StartYear]*(100)+[StartMonth])))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_End]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn] CHECK CONSTRAINT [CK_tblEmployeeFixTxn_End]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_Frequency]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn]  WITH CHECK ADD  CONSTRAINT [CK_tblEmployeeFixTxn_Frequency] CHECK  (([Frequency]='Annual' OR [Frequency]='Semi-Annual' OR [Frequency]='Quarterly' OR [Frequency]='Monthly' OR [Frequency]='Every Cycle'))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_Frequency]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn] CHECK CONSTRAINT [CK_tblEmployeeFixTxn_Frequency]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_PayOn]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn]  WITH CHECK ADD  CONSTRAINT [CK_tblEmployeeFixTxn_PayOn] CHECK  (([Frequency]='Every Cycle' AND [PayOn] IS NULL OR [Frequency]<>'Every Cycle' AND ([PayOn]='Last Cycle' OR [PayOn]='1st Cycle')))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_PayOn]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn] CHECK CONSTRAINT [CK_tblEmployeeFixTxn_PayOn]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_StartMonth]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn]  WITH CHECK ADD  CONSTRAINT [CK_tblEmployeeFixTxn_StartMonth] CHECK  (([StartMonth]>=(1) AND [StartMonth]<=(12)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_StartMonth]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn] CHECK CONSTRAINT [CK_tblEmployeeFixTxn_StartMonth]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_StartYear]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn]  WITH CHECK ADD  CONSTRAINT [CK_tblEmployeeFixTxn_StartYear] CHECK  (([StartYear]>=(2000) AND [StartYear]<=(2100)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblEmployeeFixTxn_StartYear]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblEmployeeFixTxn]'))
ALTER TABLE [dbo].[tblEmployeeFixTxn] CHECK CONSTRAINT [CK_tblEmployeeFixTxn_StartYear]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblHoliday_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]'))
ALTER TABLE [dbo].[tblHoliday]  WITH CHECK ADD  CONSTRAINT [CK_tblHoliday_InputUnit] CHECK  (([InputUnit]>=(0) AND [InputUnit]<=(3)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblHoliday_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblHoliday]'))
ALTER TABLE [dbo].[tblHoliday] CHECK CONSTRAINT [CK_tblHoliday_InputUnit]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblMinimumWage_DailyRate]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblMinimumWage]'))
ALTER TABLE [dbo].[tblMinimumWage]  WITH CHECK ADD  CONSTRAINT [CK_tblMinimumWage_DailyRate] CHECK  (([DailyRate]>(0)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblMinimumWage_DailyRate]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblMinimumWage]'))
ALTER TABLE [dbo].[tblMinimumWage] CHECK CONSTRAINT [CK_tblMinimumWage_DailyRate]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblOvertime_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]'))
ALTER TABLE [dbo].[tblOvertime]  WITH CHECK ADD  CONSTRAINT [CK_tblOvertime_InputUnit] CHECK  (([InputUnit]>=(0) AND [InputUnit]<=(3)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblOvertime_InputUnit]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblOvertime]'))
ALTER TABLE [dbo].[tblOvertime] CHECK CONSTRAINT [CK_tblOvertime_InputUnit]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblPayCycle_DailyBasis]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCycle]'))
ALTER TABLE [dbo].[tblPayCycle]  WITH CHECK ADD  CONSTRAINT [CK_tblPayCycle_DailyBasis] CHECK  (([PayCycleType]<>N'Daily' OR [RateBasis]=(1)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblPayCycle_DailyBasis]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCycle]'))
ALTER TABLE [dbo].[tblPayCycle] CHECK CONSTRAINT [CK_tblPayCycle_DailyBasis]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblPayCycle_RateBasis]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCycle]'))
ALTER TABLE [dbo].[tblPayCycle]  WITH CHECK ADD  CONSTRAINT [CK_tblPayCycle_RateBasis] CHECK  (([RateBasis]=(1) OR [RateBasis]=(0)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblPayCycle_RateBasis]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCycle]'))
ALTER TABLE [dbo].[tblPayCycle] CHECK CONSTRAINT [CK_tblPayCycle_RateBasis]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblPayCyclePeriod_Days]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCyclePeriod]'))
ALTER TABLE [dbo].[tblPayCyclePeriod]  WITH CHECK ADD  CONSTRAINT [CK_tblPayCyclePeriod_Days] CHECK  (([FromDay]>=(1) AND [FromDay]<=(31) AND ([ToDay]>=(1) AND [ToDay]<=(31)) AND ([PayDay]>=(1) AND [PayDay]<=(31))))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblPayCyclePeriod_Days]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCyclePeriod]'))
ALTER TABLE [dbo].[tblPayCyclePeriod] CHECK CONSTRAINT [CK_tblPayCyclePeriod_Days]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblPayCyclePeriod_Offsets]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCyclePeriod]'))
ALTER TABLE [dbo].[tblPayCyclePeriod]  WITH CHECK ADD  CONSTRAINT [CK_tblPayCyclePeriod_Offsets] CHECK  (([FromMonthOffset]>=(-1) AND [FromMonthOffset]<=(1) AND ([ToMonthOffset]>=(-1) AND [ToMonthOffset]<=(1))))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblPayCyclePeriod_Offsets]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblPayCyclePeriod]'))
ALTER TABLE [dbo].[tblPayCyclePeriod] CHECK CONSTRAINT [CK_tblPayCyclePeriod_Offsets]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblStatutorySchedule_Agency]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySchedule]'))
ALTER TABLE [dbo].[tblStatutorySchedule]  WITH CHECK ADD  CONSTRAINT [CK_tblStatutorySchedule_Agency] CHECK  (([Agency]=N'PagIbig' OR [Agency]=N'PhilHealth' OR [Agency]=N'SSS'))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblStatutorySchedule_Agency]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySchedule]'))
ALTER TABLE [dbo].[tblStatutorySchedule] CHECK CONSTRAINT [CK_tblStatutorySchedule_Agency]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblStatutorySchedule_Period]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySchedule]'))
ALTER TABLE [dbo].[tblStatutorySchedule]  WITH CHECK ADD  CONSTRAINT [CK_tblStatutorySchedule_Period] CHECK  (([PeriodNo]>=(1)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblStatutorySchedule_Period]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySchedule]'))
ALTER TABLE [dbo].[tblStatutorySchedule] CHECK CONSTRAINT [CK_tblStatutorySchedule_Period]
GO
IF NOT EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblStatutorySchedule_Share]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySchedule]'))
ALTER TABLE [dbo].[tblStatutorySchedule]  WITH CHECK ADD  CONSTRAINT [CK_tblStatutorySchedule_Share] CHECK  (([SharePercent]>=(0) AND [SharePercent]<=(100)))
GO
IF  EXISTS (SELECT * FROM sys.check_constraints WHERE object_id = OBJECT_ID(N'[dbo].[CK_tblStatutorySchedule_Share]') AND parent_object_id = OBJECT_ID(N'[dbo].[tblStatutorySchedule]'))
ALTER TABLE [dbo].[tblStatutorySchedule] CHECK CONSTRAINT [CK_tblStatutorySchedule_Share]
GO

SET NOEXEC OFF;
GO
PRINT 'Base schema: tapos. Susunod: 2026-11-30_Create_payroll_app_Login.sql, tapos 2026-12-01_SchemaVersion.sql';
GO
