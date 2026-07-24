using CalcioClash.data;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CalcioClash.database
{
    public class DbPlayer
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int PlayerId { get; set; }

        public string Name { get; set; }
        public string Position { get; set; }
        public int? ShirtNumber { get; set; }

        public int TeamId { get; set; }
        [ForeignKey("TeamId")]
        public virtual DBTeam Team { get; set; }
    }
}
