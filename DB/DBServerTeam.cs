using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CalcioClash.database
{
    public class DbServerTeam
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();

        public ulong ServerId { get; set; }
        [ForeignKey("ServerId")]
        public virtual DbServer Server { get; set; }

        public int TeamId { get; set; } // The API-Sports Team ID
    }
}