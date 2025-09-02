using System;
using System.Collections.Generic;
using DB.Models;
using Microsoft.EntityFrameworkCore;

namespace DB.Context;

public partial class WiDbContext : DbContext
{
    public WiDbContext()
    {
    }

    public WiDbContext(DbContextOptions<WiDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<DDS_InsertToPLCLog> DDS_InsertToPLCLog { get; set; }

    public virtual DbSet<DDS_MachinePLCMapping> DDS_MachinePLCMapping { get; set; }

    public virtual DbSet<DDS_MachinePMLog> DDS_MachinePMLog { get; set; }

    public virtual DbSet<DDS_MachineSignal> DDS_MachineSignal { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Data Source=DESKTOP-4GIM65V\\MSSQL2022;Initial Catalog=WeyiDFS;User ID=sa;Password=P@ssw0rd;Encrypt=False");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DDS_InsertToPLCLog>(entity =>
        {
            entity.HasKey(e => new { e.compid, e.siteid, e.MachineID, e.createdate }).HasName("PK__DDS_Inse__6889D5C020B05897");

            entity.ToTable(tb => tb.HasComment("科治機台更新紀錄表"));

            entity.Property(e => e.compid)
                .HasMaxLength(10)
                .HasDefaultValue("")
                .HasComment("所屬公司");
            entity.Property(e => e.siteid)
                .HasMaxLength(50)
                .HasDefaultValue("")
                .HasComment("所屬廠別");
            entity.Property(e => e.MachineID)
                .HasMaxLength(100)
                .HasDefaultValue("")
                .HasComment("機台代碼");
            entity.Property(e => e.createdate)
                .HasDefaultValueSql("(getdate())")
                .HasComment("建立時間");
            entity.Property(e => e.MachineName)
                .HasMaxLength(150)
                .HasDefaultValue("")
                .HasComment("機台名稱");
            entity.Property(e => e.MachineType)
                .HasMaxLength(30)
                .HasDefaultValue("")
                .HasComment("機台類型");
            entity.Property(e => e.deptid)
                .HasMaxLength(30)
                .HasDefaultValue("")
                .HasComment("部門代碼(樓層)");
            entity.Property(e => e.isPM)
                .HasMaxLength(10)
                .HasDefaultValue("")
                .HasComment("換水狀態");
            entity.Property(e => e.maxValue)
                .HasComment("上限值")
                .HasColumnType("decimal(15, 4)");
            entity.Property(e => e.minValue)
                .HasComment("下限值")
                .HasColumnType("decimal(15, 4)");
            entity.Property(e => e.prodlineid)
                .HasMaxLength(30)
                .HasDefaultValue("")
                .HasComment("線別");
            entity.Property(e => e.testTrigger).HasComment("測試用");
            entity.Property(e => e.updated)
                .HasMaxLength(10)
                .HasDefaultValue("N")
                .HasComment("是否更新");
            entity.Property(e => e.updatedTime)
                .HasDefaultValue(new DateTime(1900, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
                .HasComment("更新時間");
        });

        modelBuilder.Entity<DDS_MachinePLCMapping>(entity =>
        {
            entity.HasKey(e => new { e.compid, e.siteid, e.MachineID }).HasName("PK__DDS_Mach__09ABEFF8B9652A33");

            entity.ToTable(tb => tb.HasComment("科治機台PLC對照表"));

            entity.Property(e => e.compid)
                .HasMaxLength(10)
                .HasDefaultValue("")
                .HasComment("所屬公司");
            entity.Property(e => e.siteid)
                .HasMaxLength(50)
                .HasDefaultValue("")
                .HasComment("所屬廠別");
            entity.Property(e => e.MachineID)
                .HasMaxLength(100)
                .HasDefaultValue("")
                .HasComment("機台代碼");
            entity.Property(e => e.currentValue)
                .HasMaxLength(15)
                .HasDefaultValue("")
                .HasComment("現在值(的欄位)");
            entity.Property(e => e.deptid)
                .HasMaxLength(30)
                .HasDefaultValue("")
                .HasComment("部門代碼(樓層)");
            entity.Property(e => e.isPM)
                .HasMaxLength(15)
                .HasDefaultValue("")
                .HasComment("換水中(的欄位)");
            entity.Property(e => e.maxValue)
                .HasMaxLength(15)
                .HasDefaultValue("")
                .HasComment("上限值(的欄位)");
            entity.Property(e => e.minValue)
                .HasMaxLength(15)
                .HasDefaultValue("")
                .HasComment("下限值(的欄位)");
            entity.Property(e => e.testTrigger)
                .HasMaxLength(20)
                .HasDefaultValue("0");
        });

        modelBuilder.Entity<DDS_MachinePMLog>(entity =>
        {
            entity.HasKey(e => new { e.compid, e.siteid, e.MachineID, e.Createdate }).HasName("PK__DDS_Mach__C2C3EAFE95DBC4E9");

            entity.ToTable(tb => tb.HasComment("科治機台換水紀錄表"));

            entity.Property(e => e.compid)
                .HasMaxLength(10)
                .HasDefaultValue("")
                .HasComment("所屬公司");
            entity.Property(e => e.siteid)
                .HasMaxLength(50)
                .HasDefaultValue("")
                .HasComment("所屬廠別");
            entity.Property(e => e.MachineID)
                .HasMaxLength(100)
                .HasDefaultValue("")
                .HasComment("機台代碼");
            entity.Property(e => e.Createdate)
                .HasDefaultValueSql("(getdate())")
                .HasComment("建立時間");
            entity.Property(e => e.EndTime)
                .HasDefaultValue(new DateTime(1900, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
                .HasComment("結束時間");
            entity.Property(e => e.MachineName)
                .HasMaxLength(150)
                .HasDefaultValue("")
                .HasComment("機台名稱");
            entity.Property(e => e.StartTime)
                .HasDefaultValueSql("(getdate())")
                .HasComment("開始時間");
            entity.Property(e => e.currentValue)
                .HasComment("現在值")
                .HasColumnType("decimal(15, 4)");
            entity.Property(e => e.deptid)
                .HasMaxLength(30)
                .HasDefaultValue("")
                .HasComment("部門代碼(樓層)");
            entity.Property(e => e.maxValue)
                .HasComment("最大值")
                .HasColumnType("decimal(15, 4)");
            entity.Property(e => e.minValue)
                .HasComment("最小值")
                .HasColumnType("decimal(15, 4)");
            entity.Property(e => e.prodlineid)
                .HasMaxLength(30)
                .HasDefaultValue("")
                .HasComment("線別");
        });

        modelBuilder.Entity<DDS_MachineSignal>(entity =>
        {
            entity.HasKey(e => new { e.PK_ID, e.MachineID });

            entity.ToTable(tb => tb.HasTrigger("DDS_MachineSignal_Update"));

            entity.Property(e => e.PK_ID)
                .HasMaxLength(100)
                .HasDefaultValue("")
                .HasComment("資料鍵值");
            entity.Property(e => e.MachineID)
                .HasMaxLength(30)
                .HasDefaultValue("")
                .HasComment("機台編號");
            entity.Property(e => e.SignalName)
                .HasMaxLength(250)
                .HasDefaultValue("")
                .HasComment("訊號名稱");
            entity.Property(e => e.StartTime)
                .HasDefaultValueSql("(getdate())")
                .HasComment("訊號接收時間");
            entity.Property(e => e.StorageTime)
                .HasDefaultValueSql("(getdate())")
                .HasComment("儲存時間");
            entity.Property(e => e.Value)
                .HasMaxLength(250)
                .HasComment("訊號值");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
