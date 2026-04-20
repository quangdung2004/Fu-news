using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Assignment1.Models;

[Table("RefreshToken")]
[Index("Token", Name = "UQ__RefreshT__1EB4F8173FA581DF", IsUnique = true)]
public partial class RefreshToken
{
    [Key]
    public int Id { get; set; }

    [StringLength(200)]
    [Unicode(false)]
    public string Token { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime ExpiryDate { get; set; }

    public bool IsRevoked { get; set; }

    [Column("AccountID")]
    public short AccountId { get; set; }

    [ForeignKey("AccountId")]
    [InverseProperty("RefreshTokens")]
    public virtual SystemAccount Account { get; set; } = null!;
}
