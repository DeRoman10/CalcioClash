using CalcioClash.data;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CalcioClash.database
{
    public class DBTeam
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)] // API-Sports Team ID
        public int TeamId { get; set; }
        public string Name { get; set; }
        public string LogoUrl { get; set; }

        // Navigation: A team has many players
        public virtual ICollection<DbPlayer> Squad { get; set; } = new List<DbPlayer>();
    }
}
