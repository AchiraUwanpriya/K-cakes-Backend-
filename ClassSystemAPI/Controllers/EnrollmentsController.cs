using System.Linq;
using System.Net;
using System.Web.Http;
using System.Data.Entity;
using ClassSystemAPI.Models;
using System;

namespace ClassSystemAPI.Controllers
{
    public class EnrollmentsController : ApiController
    {
        private ClassSystemContext db = new ClassSystemContext();

        public EnrollmentsController()
        {
            db.Configuration.LazyLoadingEnabled = false;
            db.Configuration.ProxyCreationEnabled = false;
        }

        // GET: api/Enrollments
        //public IQueryable<Enrollment> GetEnrollments()
        //{
        //    return db.Enrollments.Include(e => e.Course).Include(e => e.Student);
        //}

        public IHttpActionResult GetEnrollments()
        {
            var enrollments = db.Enrollments
                .Include(e => e.Course)
                .Include(e => e.Student)
                .Select(e => new
                {
                    e.EnrollmentID,
                    e.EnrollmentDate,
                    e.IsActive,
                })
                .ToList();

            return Ok(enrollments);
        }

        // GET: api/Enrollments/5
        public IHttpActionResult GetEnrollment(int id)
        {
            var enrollment = db.Enrollments
                 .Include(e => e.Student)
                .Where(e => e.EnrollmentID == id)
                .Select(e => new
                {
                    e.EnrollmentID,
                    e.EnrollmentDate,
                    e.IsActive,

                    Course = new
                    {
                        e.Course.CourseID,
                        e.Course.CourseName,
                        e.Course.Description,
                        Teachers = db.CourseTeachers
                            .Where(ct => ct.CourseID == e.Course.CourseID && ct.IsActive)
                            .Select(ct => new
                            {
                                ct.Teacher.TeacherID,
                                ct.Teacher.User.Username
                            }).ToList()
                    },

                    Student = new
                    {
                        e.Student.StudentID,
                    }
                })
                .FirstOrDefault();

            if (enrollment == null)
                return NotFound();

            return Ok(enrollment);
        }

        // NEW: api/Enrollments/Student/{studentId} - Courses for a student
        [HttpGet]
        [Route("api/Enrollments/Student/{studentId}")]
        public IHttpActionResult GetStudentCourses(int studentId)
        {
            var studentExists = db.Students.Any(s => s.StudentID == studentId);
            if (!studentExists) return NotFound();

            var courses = db.Enrollments
                .Where(e => e.StudentID == studentId && e.IsActive)
                .Include(e => e.Course.CourseSubjects.Select(cs => cs.Subject))
                .Select(e => new
                {
                    e.EnrollmentID,
                    e.EnrollmentDate,
                    Course = new
                    {
                        e.Course.CourseID,
                        e.Course.CourseName,
                        e.Course.CourseCode,
                        e.Course.AcademicYear,
                        e.Course.Description,
                        Subjects = e.Course.CourseSubjects
                            .Where(cs => cs.IsActive)
                            .Select(cs => new
                            {
                                cs.Subject.SubjectID,
                                cs.Subject.Description
                            }),
                        Teachers = db.CourseTeachers
                            .Where(ct => ct.CourseID == e.Course.CourseID && ct.IsActive)
                            .Select(ct => new
                            {
                                ct.Teacher.TeacherID,
                                ct.Teacher.User.FirstName,
                                ct.Teacher.User.LastName,
                                ct.Teacher.User.Username
                            }).ToList()
                    }
                })
                .ToList();

            return Ok(courses);
        }

        // POST: api/Enrollments
        public IHttpActionResult PostEnrollment(Enrollment enrollment)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            db.Enrollments.Add(enrollment);
            db.SaveChanges();

            var subj = db.Subjects.Find(enrollment.SubjectID);
            if(subj != null && subj.MonthlyFee.HasValue && subj.MonthlyFee.Value > 0 && !db.Payment.Any(p => p.EnrollmentID == enrollment.EnrollmentID))
            {
                int months = subj.Duration_In_Months ?? 1;
                db.Payment.Add(new Payment
                {
                    EnrollmentID = enrollment.EnrollmentID,
                    TotalAmount = subj.TotalFee.HasValue && subj.TotalFee.Value > 0
                        ? subj.TotalFee.Value
                        : subj.MonthlyFee.Value * months * 4,
                    PaidAmount = 0,
                    Status = "PENDING",
                    CreatedDate = DateTime.Now
                });
                db.SaveChanges();
            }

            return CreatedAtRoute("DefaultApi", new { id = enrollment.EnrollmentID }, enrollment);
        }

        // PUT: api/Enrollments/5
        public IHttpActionResult PutEnrollment(int id, Enrollment enrollment)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            if (id != enrollment.EnrollmentID)
                return BadRequest();

            db.Entry(enrollment).State = EntityState.Modified;
            db.SaveChanges();

            return StatusCode(HttpStatusCode.NoContent);
        }

        // DELETE: api/Enrollments/5
        public IHttpActionResult DeleteEnrollment(int id)
        {
            var enrollment = db.Enrollments.Find(id);
            if (enrollment == null)
                return NotFound();

            enrollment.IsActive = false;
            db.SaveChanges();

            return Ok(enrollment);
        }
    }
}
