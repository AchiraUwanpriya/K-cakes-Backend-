using System.Linq;
using System.Net;
using System.Web.Http;
using System.Data.Entity;
using ClassSystemAPI.Models;
using ClassSystemAPI.Models.DTOs;
using System.Collections.Generic;

namespace ClassSystemAPI.Controllers
{
    public class CoursesController : ApiController
    {
        private ClassSystemContext db = new ClassSystemContext();
        public CoursesController()
        {
            db.Configuration.LazyLoadingEnabled = false;
            db.Configuration.ProxyCreationEnabled = false;
        }

        // GET: api/Courses
        public IHttpActionResult GetCourses()
        {
            var courses = db.Courses
                .Select(c => new
                {
                    c.CourseID,
                    c.CourseName,
                    c.CourseCode,
                    c.AcademicYear,
                    c.Description,
                    c.IsActive,
                    Subjects = c.CourseSubjects.Where(cs => cs.IsActive).Select(cs => new
                    {
                        cs.Subject.SubjectID,
                        cs.Subject.SubjectName,
                        cs.Subject.SubjectCode,
                        cs.Subject.IsActive
                    }).ToList(),
                    Teachers = c.CourseTeachers.Where(ct => ct.IsActive).Select(ct => new
                    {
                        ct.Teacher.TeacherID,
                        User = new
                        {
                            ct.Teacher.User.UserID,
                            ct.Teacher.User.Username,
                            ct.Teacher.User.FirstName,
                            ct.Teacher.User.LastName
                        }
                    }).ToList()
                })
                .ToList();

            return Ok(courses);
        }

        // GET: api/Courses/5
        public IHttpActionResult GetCourse(int id)
        {
            var course = db.Courses
                .Where(c => c.CourseID == id)
                .Select(c => new
                {
                    c.CourseID,
                    c.CourseName,
                    c.CourseCode,
                    c.AcademicYear,
                    c.Description,
                    c.IsActive,
                    Subjects = c.CourseSubjects.Where(cs => cs.IsActive).Select(cs => new
                    {
                        cs.Subject.SubjectID,
                        cs.Subject.SubjectName,
                        cs.Subject.SubjectCode,
                        cs.Subject.IsActive,
                        cs.Subject.Duration_In_Months,
                        cs.Subject.MonthlyFee,
                        cs.Subject.TotalFee
                    }).ToList(),
                    Teachers = c.CourseTeachers.Where(ct => ct.IsActive).Select(ct => new
                    {
                        ct.Teacher.TeacherID,
                        User = new
                        {
                            ct.Teacher.User.UserID,
                            ct.Teacher.User.Username,
                            ct.Teacher.User.FirstName,
                            ct.Teacher.User.LastName
                        }
                    }).ToList()
                })
                .FirstOrDefault();

            if (course == null)
                return NotFound();

            return Ok(course);
        }

        // Teacher ids from the request. Accepts TeacherIDs, or the old single TeacherID.
        // Returns null when the request says nothing about teachers.
        private static List<int> RequestedTeacherIds(CourseCreateDto dto)
        {
            if (dto.TeacherIDs != null)
                return dto.TeacherIDs.Where(t => t != 0).Distinct().ToList();

            if (dto.TeacherID != 0)
                return new List<int> { dto.TeacherID };

            return null;
        }

        // True when another course already uses this code
        private bool CodeTaken(string code, int? exceptCourseId)
        {
            if (string.IsNullOrWhiteSpace(code)) return false;
            var c = code.Trim();
            return db.Courses.Any(x => x.CourseCode == c && (exceptCourseId == null || x.CourseID != exceptCourseId.Value));
        }

        // POST: api/Courses
        public IHttpActionResult PostCourse(CourseCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var subjectIds = (dto.SubjectIDs ?? new List<int>()).Distinct().ToList();

            // Validate provided subject IDs exist
            if (subjectIds.Any())
            {
                var existingSubjectIds = db.Subjects
                    .Where(s => subjectIds.Contains(s.SubjectID))
                    .Select(s => s.SubjectID)
                    .ToList();

                var missing = subjectIds.Except(existingSubjectIds).ToList();
                if (missing.Any())
                    return BadRequest($"Invalid SubjectIDs: {string.Join(",", missing)}");
            }

            if (dto.CourseCode != null) dto.CourseCode = dto.CourseCode.Trim();
            if (CodeTaken(dto.CourseCode, null))
                return BadRequest("This course code is already in use");

            // A course needs at least one teacher
            var teacherIds = RequestedTeacherIds(dto);
            if (teacherIds == null || !teacherIds.Any())
                return BadRequest("Choose at least one teacher for this course.");

            var existingTeacherIds = db.Teachers
                .Where(t => teacherIds.Contains(t.TeacherID))
                .Select(t => t.TeacherID)
                .ToList();

            var missingTeachers = teacherIds.Except(existingTeacherIds).ToList();
            if (missingTeachers.Any())
                return BadRequest($"Invalid TeacherIDs: {string.Join(",", missingTeachers)}");

            using (var tx = db.Database.BeginTransaction())
            {
                var course = new Course
                {
                    CourseName = dto.CourseName,
                    CourseCode = dto.CourseCode,
                    AcademicYear = dto.AcademicYear,
                    Description = dto.Description,
                    IsActive = dto.IsActive
                };

                db.Courses.Add(course);
                db.SaveChanges();

                foreach (var sid in subjectIds)
                {
                    db.CourseSubjects.Add(new CourseSubjects { CourseID = course.CourseID, SubjectID = sid });
                }

                foreach (var tid in teacherIds)
                {
                    db.CourseTeachers.Add(new CourseTeacher { CourseID = course.CourseID, TeacherID = tid });
                }

                db.SaveChanges();
                tx.Commit();

                // Build response similar to GET
                var created = db.Courses
                    .Where(c => c.CourseID == course.CourseID)
                    .Select(c => new
                    {
                        c.CourseID,
                        c.CourseName,
                        c.CourseCode,
                        c.AcademicYear,
                        c.Description,
                        c.IsActive,
                        Subjects = c.CourseSubjects.Where(cs => cs.IsActive).Select(cs => new
                        {
                            cs.Subject.SubjectID,
                            cs.Subject.SubjectName,
                            cs.Subject.SubjectCode
                        }).ToList(),
                        Teachers = c.CourseTeachers.Where(ct => ct.IsActive).Select(ct => new
                        {
                            ct.Teacher.TeacherID
                        }).ToList()
                    })
                    .FirstOrDefault();

                return CreatedAtRoute("DefaultApi", new { id = course.CourseID }, created);
            }
        }

        // PUT: api/Courses/5
        public IHttpActionResult PutCourse(int id, CourseCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var course = db.Courses.Find(id);
            if (course == null)
                return NotFound();

            var subjectIds = (dto.SubjectIDs ?? new List<int>()).Distinct().ToList();

            // Validate provided subject IDs exist before mutating existing links
            if (subjectIds.Any())
            {
                var existingSubjectIds = db.Subjects
                    .Where(s => subjectIds.Contains(s.SubjectID))
                    .Select(s => s.SubjectID)
                    .ToList();

                var missing = subjectIds.Except(existingSubjectIds).ToList();
                if (missing.Any())
                    return BadRequest($"Invalid SubjectIDs: {string.Join(",", missing)}");
            }

            if (dto.CourseCode != null) dto.CourseCode = dto.CourseCode.Trim();
            if (CodeTaken(dto.CourseCode, id))
                return BadRequest("This course code is already in use");

            // null = the request did not mention teachers, so leave them as they are
            var teacherIds = RequestedTeacherIds(dto);
            if (teacherIds != null)
            {
                if (!teacherIds.Any())
                    return BadRequest("Choose at least one teacher for this course.");

                var existingTeacherIds = db.Teachers
                    .Where(t => teacherIds.Contains(t.TeacherID))
                    .Select(t => t.TeacherID)
                    .ToList();

                var missingTeachers = teacherIds.Except(existingTeacherIds).ToList();
                if (missingTeachers.Any())
                    return BadRequest($"Invalid TeacherIDs: {string.Join(",", missingTeachers)}");
            }

            using (var tx = db.Database.BeginTransaction())
            {
                course.CourseName = dto.CourseName;
                course.CourseCode = dto.CourseCode;
                course.AcademicYear = dto.AcademicYear;
                course.Description = dto.Description;
                course.IsActive = dto.IsActive;

                // Class links: switch on or off, never delete
                var existing = db.CourseSubjects.Where(cs => cs.CourseID == id).ToList();
                foreach (var link in existing)
                {
                    link.IsActive = subjectIds.Contains(link.SubjectID);
                }

                foreach (var sid in subjectIds)
                {
                    if (!existing.Any(l => l.SubjectID == sid))
                    {
                        db.CourseSubjects.Add(new CourseSubjects { CourseID = id, SubjectID = sid });
                    }
                }

                // Teacher links: switch on or off, never delete
                if (teacherIds != null)
                {
                    var existingTeachers = db.CourseTeachers.Where(ct => ct.CourseID == id).ToList();
                    foreach (var link in existingTeachers)
                    {
                        link.IsActive = teacherIds.Contains(link.TeacherID);
                    }

                    foreach (var tid in teacherIds)
                    {
                        if (!existingTeachers.Any(l => l.TeacherID == tid))
                        {
                            db.CourseTeachers.Add(new CourseTeacher { CourseID = id, TeacherID = tid });
                        }
                    }
                }

                db.Entry(course).State = EntityState.Modified;
                db.SaveChanges();

                tx.Commit();
            }

            return StatusCode(HttpStatusCode.NoContent);
        }

        // DELETE: api/Courses/5
        public IHttpActionResult DeleteCourse(int id)
        {
            var course = db.Courses.Find(id);
            if (course == null)
                return NotFound();

            // Nothing is deleted: the course and its links are switched off
            foreach (var link in db.CourseSubjects.Where(cs => cs.CourseID == id).ToList())
            {
                link.IsActive = false;
            }

            foreach (var link in db.CourseTeachers.Where(ct => ct.CourseID == id).ToList())
            {
                link.IsActive = false;
            }

            course.IsActive = false;
            db.SaveChanges();

            return Ok(new { course.CourseID, course.IsActive });
        }
    }
}