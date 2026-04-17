using Dominio.Entidades;
using Infrastructura.Security;
using Microsoft.EntityFrameworkCore;
using SoftFluent.EntityFrameworkCore.DataEncryption;

namespace Infrastructura.Contexto;

public partial class TFGContext : DbContext
{
    public TFGContext(DbContextOptions<TFGContext> options)
        : base(options)
    {
        this.AsDgml();
    }

   

    public virtual DbSet<Account> Accounts { get; set; }

    public virtual DbSet<AccountCredential> AccountCredentials { get; set; }

    public virtual DbSet<AccountToken> AccountTokens { get; set; }

    public virtual DbSet<BonusRecord> BonusRecords { get; set; }

    public virtual DbSet<Attendance> Attendances { get; set; }

    public virtual DbSet<Canton> Cantons { get; set; }

    public virtual DbSet<Company> Companies { get; set; }

    public virtual DbSet<DeductionType> DeductionTypes { get; set; }

    public virtual DbSet<Department> Departments { get; set; }

    public virtual DbSet<District> Districts { get; set; }

    public virtual DbSet<EarningType> EarningTypes { get; set; }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<EmployeeDeduction> EmployeeDeductions { get; set; }

    public virtual DbSet<EmploymentContract> EmploymentContracts { get; set; }

    public virtual DbSet<Holiday> Holidays { get; set; }

    public virtual DbSet<JobPosition> JobPositions { get; set; }

    public virtual DbSet<LeaveAttachment> LeaveAttachments { get; set; }

    public virtual DbSet<LeaveRequest> LeaveRequests { get; set; }

    public virtual DbSet<LeaveType> LeaveTypes { get; set; }

    public virtual DbSet<OvertimeEntry> OvertimeEntries { get; set; }

    public virtual DbSet<OvertimeRequest> OvertimeRequests { get; set; }

    public virtual DbSet<PayrollCalendar> PayrollCalendars { get; set; }

    public virtual DbSet<PayrollPeriod> PayrollPeriods { get; set; }

    public virtual DbSet<PayrollRun> PayrollRuns { get; set; }

    public virtual DbSet<Payslip> Payslips { get; set; }

    public virtual DbSet<PayslipDeduction> PayslipDeductions { get; set; }

    public virtual DbSet<PayslipEarning> PayslipEarnings { get; set; }

    public virtual DbSet<Person> People { get; set; }

    public virtual DbSet<Province> Provinces { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Termination> Terminations { get; set; }

    public virtual DbSet<WorkSchedule> WorkSchedules { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Account");

            entity.HasIndex(e => new { e.CompanyUuid, e.PersonUuid }, "UX_Account_Company_Person").IsUnique();

            entity.HasIndex(e => e.EmployeeUuid, "UX_Account_Employee").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.CompanyUu).WithMany(p => p.Accounts)
                .HasForeignKey(d => d.CompanyUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Account_Company");

            entity.HasOne(d => d.EmployeeUu).WithOne(p => p.Account)
                .HasForeignKey<Account>(d => d.EmployeeUuid)
                .HasConstraintName("FK_Account_Employee");

            entity.HasOne(d => d.PersonUu).WithMany(p => p.Accounts)
                .HasForeignKey(d => d.PersonUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Account_Person");

            entity.HasOne(d => d.RoleUu).WithMany(p => p.Accounts)
                .HasForeignKey(d => d.RoleUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Account_Role");

            entity.HasOne(a => a.AccountTokens).WithOne(t => t.AccountUu)
            .HasForeignKey<AccountToken>(t => t.AccountUuid);
        });

        modelBuilder.Entity<AccountCredential>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("AccountCredential");

            entity.HasIndex(e => e.AccountUuid, "UX_AccountCredential_Account").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Password)
                .IsRequired()
                .HasMaxLength(250);
            entity.Property(e => e.Salt);

            entity.HasOne(d => d.AccountUu).WithOne(p => p.AccountCredential)
                .HasForeignKey<AccountCredential>(d => d.AccountUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AccountCredential_Account");
        });

        modelBuilder.Entity<AccountToken>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("AccountToken");

            entity.HasIndex(e => e.RefreshToken, "UX_AccountToken_RefreshToken").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Device).HasMaxLength(120);
            entity.Property(e => e.Ip).HasMaxLength(45);
            entity.Property(e => e.RefreshToken)
                .IsRequired()
                .HasMaxLength(300);
        });

        modelBuilder.Entity<BonusRecord>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("BonusRecord");

            entity.HasIndex(e => new { e.EmployeeUuid, e.Year }, "UX_Bonus_Employee_Year").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.BonusAmount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.BaseAmount).HasColumnType("decimal(18, 4)");

            entity.HasOne(d => d.EmployeeUu).WithMany(p => p.BonusRecords)
                .HasForeignKey(d => d.EmployeeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BonusRecord_Employee");
        });

        modelBuilder.Entity<Attendance>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Attendance");

            entity.HasIndex(e => new { e.EmployeeUuid, e.WorkDate }, "UX_Attendance_Employee_Date").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.HoursWorked).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.Status).HasMaxLength(30);

            entity.HasOne(d => d.EmployeeUu).WithMany(p => p.Attendances)
                .HasForeignKey(d => d.EmployeeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Attendance_Employee");
        });

        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Company");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.CountryCode)
                .IsRequired()
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.LegalId)
                .HasMaxLength(50);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);
        });

        modelBuilder.Entity<DeductionType>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("DeductionType");

            entity.HasIndex(e => e.Code, "UQ_DeductionType_Code").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Code)
                .IsRequired()
                .HasMaxLength(30);
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.Scope)
                .IsRequired()
                .HasMaxLength(20);
        });

        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Department");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(150);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.CompanyUu).WithMany(p => p.Departments)
                .HasForeignKey(d => d.CompanyUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Department_Company");
        });

        modelBuilder.Entity<EarningType>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("EarningType");

            entity.HasIndex(e => e.Code, "UQ_EarningType_Code").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Code)
                .IsRequired()
                .HasMaxLength(30);
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);
        });

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Employee");

            entity.HasIndex(e => new { e.CompanyUuid, e.PersonUuid }, "UX_Employee_Company_Person").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.CompanyUu).WithMany(p => p.Employees)
                .HasForeignKey(d => d.CompanyUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Employee_Company");

            entity.HasOne(d => d.DepartmentUu).WithMany(p => p.Employees)
                .HasForeignKey(d => d.DepartmentUuid)
                .HasConstraintName("FK_Employee_Department");

            entity.HasOne(d => d.JobPositionUu).WithMany(p => p.Employees)
                .HasForeignKey(d => d.JobPositionUuid)
                .HasConstraintName("FK_Employee_JobPosition");

            entity.HasOne(d => d.PersonUu).WithMany(p => p.Employees)
                .HasForeignKey(d => d.PersonUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Employee_Person");
        });

        modelBuilder.Entity<EmployeeDeduction>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("EmployeeDeduction");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Frequency)
                .IsRequired()
                .HasMaxLength(20);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.DeductionTypeUu).WithMany(p => p.EmployeeDeductions)
                .HasForeignKey(d => d.DeductionTypeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EmployeeDeduction_DeductionType");

            entity.HasOne(d => d.EmployeeUu).WithMany(p => p.EmployeeDeductions)
                .HasForeignKey(d => d.EmployeeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EmployeeDeduction_Employee");
        });

        modelBuilder.Entity<EmploymentContract>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("EmploymentContract");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.BaseSalary).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Currency)
                .IsRequired()
                .HasMaxLength(3)
                .IsUnicode(false)
                .IsFixedLength();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.PayFrequency)
                .IsRequired()
                .HasMaxLength(20);
            entity.Property(e => e.SalaryType)
                .IsRequired()
                .HasMaxLength(20);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.EmployeeUu).WithMany(p => p.EmploymentContracts)
                .HasForeignKey(d => d.EmployeeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EmploymentContract_Employee");

            entity.HasOne(d => d.WorkScheduleUu).WithMany(p => p.EmploymentContracts)
                .HasForeignKey(d => d.WorkScheduleUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_EmploymentContract_WorkSchedule");
        });

        modelBuilder.Entity<Holiday>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Holiday");

            entity.HasIndex(e => new { e.CompanyUuid, e.Date }, "UX_Holiday_Company_Date").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(120);

            entity.HasOne(d => d.CompanyUu).WithMany(p => p.Holidays)
                .HasForeignKey(d => d.CompanyUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Holiday_Company");
        });

        modelBuilder.Entity<JobPosition>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("JobPosition");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(150);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.CompanyUu).WithMany(p => p.JobPositions)
                .HasForeignKey(d => d.CompanyUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JobPosition_Company");
        });

        modelBuilder.Entity<LeaveAttachment>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("LeaveAttachment");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.ContentBase64)
                .IsRequired()
                .IsUnicode(false);
            entity.Property(e => e.ContentType)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.FileName)
                .IsRequired()
                .HasMaxLength(260);
            entity.Property(e => e.Sha256)
                .IsRequired()
                .HasMaxLength(64)
                .IsUnicode(false)
                .IsFixedLength();

            entity.HasOne(d => d.LeaveRequestUu).WithMany(p => p.LeaveAttachments)
                .HasForeignKey(d => d.LeaveRequestUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LeaveAttachment_LeaveRequest");
        });

        modelBuilder.Entity<LeaveRequest>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("LeaveRequest");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.ApprovedBy).HasMaxLength(150);
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Reason).HasMaxLength(300);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);
            entity.Property(e => e.TotalDays).HasColumnType("decimal(6, 2)");

            entity.HasOne(d => d.EmployeeUu).WithMany(p => p.LeaveRequests)
                .HasForeignKey(d => d.EmployeeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LeaveRequest_Employee");

            entity.HasOne(d => d.LeaveTypeUu).WithMany(p => p.LeaveRequests)
                .HasForeignKey(d => d.LeaveTypeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LeaveRequest_LeaveType");
        });

        modelBuilder.Entity<LeaveType>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("LeaveType");

            entity.HasIndex(e => e.Code, "UQ_LeaveType_Code").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Code)
                .IsRequired()
                .HasMaxLength(30);
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.PaidPolicy)
                .IsRequired()
                .HasMaxLength(20);
        });

        modelBuilder.Entity<OvertimeEntry>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("OvertimeEntry");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.HoursApproved).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.RateType)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.OvertimeRequestUu).WithMany(p => p.OvertimeEntries)
                .HasForeignKey(d => d.OvertimeRequestUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OvertimeEntry_Request");
        });

        modelBuilder.Entity<OvertimeRequest>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("OvertimeRequest");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.HoursRequested).HasColumnType("decimal(6, 2)");
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.EmployeeUu).WithMany(p => p.OvertimeRequests)
                .HasForeignKey(d => d.EmployeeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_OvertimeRequest_Employee");
        });

        modelBuilder.Entity<PayrollCalendar>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("PayrollCalendar");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Frequency)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.CompanyUu).WithMany(p => p.PayrollCalendars)
                .HasForeignKey(d => d.CompanyUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PayrollCalendar_Company");
        });

        modelBuilder.Entity<PayrollPeriod>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("PayrollPeriod");

            entity.HasIndex(e => new { e.CalendarUuid, e.PeriodNo }, "UX_PayrollPeriod_Calendar_Period").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.CalendarUu).WithMany(p => p.PayrollPeriods)
                .HasForeignKey(d => d.CalendarUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PayrollPeriod_Calendar");
        });

        modelBuilder.Entity<PayrollRun>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("PayrollRun");

            entity.HasIndex(e => new { e.PeriodUuid, e.RunNo }, "UX_PayrollRun_Period_RunNo").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);

            entity.HasOne(d => d.PeriodUu).WithMany(p => p.PayrollRuns)
                .HasForeignKey(d => d.PeriodUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PayrollRun_Period");
        });

        modelBuilder.Entity<Payslip>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Payslip");

            entity.HasIndex(e => new { e.PayrollRunUuid, e.EmployeeUuid }, "UX_Payslip_Run_Employee").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.GrossEarnings).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.TotalDeductions).HasColumnType("decimal(18, 4)");

            entity.HasOne(d => d.EmployeeUu).WithMany(p => p.Payslips)
                .HasForeignKey(d => d.EmployeeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payslip_Employee");

            entity.HasOne(d => d.PayrollRunUu).WithMany(p => p.Payslips)
                .HasForeignKey(d => d.PayrollRunUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Payslip_Run");
        });

        modelBuilder.Entity<PayslipDeduction>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("PayslipDeduction");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");

            entity.HasOne(d => d.DeductionTypeUu).WithMany(p => p.PayslipDeductions)
                .HasForeignKey(d => d.DeductionTypeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PayslipDeduction_DeductionType");

            entity.HasOne(d => d.PayslipUu).WithMany(p => p.PayslipDeductions)
                .HasForeignKey(d => d.PayslipUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PayslipDeduction_Payslip");
        });

        modelBuilder.Entity<PayslipEarning>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("PayslipEarning");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Amount).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Rate).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.Units).HasColumnType("decimal(12, 4)");

            entity.HasOne(d => d.EarningTypeUu).WithMany(p => p.PayslipEarnings)
                .HasForeignKey(d => d.EarningTypeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PayslipEarning_EarningType");

            entity.HasOne(d => d.PayslipUu).WithMany(p => p.PayslipEarnings)
                .HasForeignKey(d => d.PayslipUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PayslipEarning_Payslip");
        });

        modelBuilder.Entity<Person>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Person");

            entity.HasIndex(e => e.Email, "UQ_Person_Email").IsUnique();

            entity.HasIndex(e => e.NationalId, "UQ_Person_NationalId").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Email)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(e => e.FirstName)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.LastName)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.NationalId)
                .IsRequired()
                .HasMaxLength(30);
            entity.Property(e => e.Phone).HasMaxLength(50);

            entity.Property(e => e.DateOfBirth).IsRequired(false);

            entity.Property(e => e.Address).HasMaxLength(350);

            entity.Property(e => e.SpouseCredit)
                .HasConversion(
                    v => v.HasValue ? (v.Value ? 1 : 0) : (int?)null,
                    v => v.HasValue ? v.Value == 1 : (bool?)null);

            entity.HasOne(d => d.DistrictUu).WithMany(p => p.People)
                .HasForeignKey(d => d.DistrictUuid)
                .HasConstraintName("FK_Person_District");
        });

        modelBuilder.Entity<Province>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Province");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);
        });

        modelBuilder.Entity<Canton>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Canton");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.HasOne(d => d.Province).WithMany(p => p.Cantons)
                .HasForeignKey(d => d.ProvinceUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Canton_Province");
        });

        modelBuilder.Entity<District>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("District");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.HasOne(d => d.Canton).WithMany(p => p.Districts)
                .HasForeignKey(d => d.CantonUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_District_Canton");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Role");

            entity.HasIndex(e => e.Name, "UQ_Role_Name").IsUnique();

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(60);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20);
        });

        modelBuilder.Entity<Termination>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("Termination");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.NoticePaid).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Reason)
                .IsRequired()
                .HasMaxLength(200);
            entity.Property(e => e.SeverancePaid).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.UnusedVacationPaid).HasColumnType("decimal(18, 4)");

            entity.HasOne(d => d.EmployeeUu).WithMany(p => p.Terminations)
                .HasForeignKey(d => d.EmployeeUuid)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Termination_Employee");
        });

        modelBuilder.Entity<WorkSchedule>(entity =>
        {
            entity.HasKey(e => e.Uuid);

            entity.ToTable("WorkSchedule");

            entity.Property(e => e.Uuid).ValueGeneratedNever();
            entity.Property(e => e.DeletedBy).HasMaxLength(100);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(80);
            entity.Property(e => e.DayStart)
                .IsRequired();
            entity.Property(e => e.DayEnd)
                .IsRequired();

            entity.Property(e => e.DaysOfWeek).IsRequired(false);
            entity.Property(e => e.Notes).HasMaxLength(400);
            entity.Property(e => e.WeeklyHours).HasColumnType("decimal(5, 2)");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}