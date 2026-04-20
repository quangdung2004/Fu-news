using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Assignment1.Models;

[Table("AuditLog")]
[Index("CreatedAt", Name = "IX_AuditLog_CreatedAt", AllDescending = true)]
[Index("Entity", Name = "IX_AuditLog_Entity")]
[Index("UserId", Name = "IX_AuditLog_UserId")]
public partial class AuditLog
{
    [Key]
    public int Id { get; set; }

    public short? UserId { get; set; }

    [StringLength(100)]
    public string? UserEmail { get; set; }

    [StringLength(20)]
    public string Action { get; set; } = null!;

    [StringLength(100)]
    public string Entity { get; set; } = null!;

    public string? BeforeJson { get; set; }

    public string? AfterJson { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }
}
