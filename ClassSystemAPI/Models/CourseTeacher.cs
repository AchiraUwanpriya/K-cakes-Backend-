using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ClassSystemAPI.Models
{
    public class CourseTeacher
    {
        [Key, Column(Order = 0)]
        public int CourseID { get; set; }

        [Key, Column(Order = 1)]
        public int TeacherID { get; set; }

        public bool IsActive { get; set; } = true;

        [ForeignKey("CourseID")]
        public virtual Course Course { get; set; }

        [ForeignKey("TeacherID")]
        public virtual Teacher Teacher { get; set; }
    }
}