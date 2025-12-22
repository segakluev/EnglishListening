using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MvcEnglishListening.Data;
using MvcEnglishListening.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace MvcEnglishListening.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class StudentResultsController : ControllerBase
    {
        private readonly MvcEnglishListeningContext _context;
        private readonly UserManager<User> _userManager;

        public StudentResultsController(MvcEnglishListeningContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: api/studentresults - Только для админа/учителя
        [HttpGet]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<ActionResult<StudentResultsResponse>> GetStudentResults(
            [FromQuery] string studentId = null,
            [FromQuery] int? lessonId = null,
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var query = _context.StudentResults.AsQueryable();

            // Фильтрация
            if (!string.IsNullOrEmpty(studentId))
            {
                query = query.Where(sr => sr.StudentId.Contains(studentId) ||
                                          sr.StudentName.Contains(studentId));
            }

            if (lessonId.HasValue)
            {
                query = query.Where(sr => sr.AudioLessonId == lessonId.Value);
            }

            if (startDate.HasValue)
            {
                query = query.Where(sr => sr.CompletedDate >= startDate.Value);
            }

            if (endDate.HasValue)
            {
                query = query.Where(sr => sr.CompletedDate <= endDate.Value.AddDays(1));
            }

            query = query.OrderByDescending(sr => sr.CompletedDate);

            // Получаем статистику
            var resultsList = await query.ToListAsync();
            var stats = new
            {
                TotalResults = resultsList.Count,
                AverageScore = resultsList.Any() ? Math.Round(resultsList.Average(sr => sr.Percentage), 2) : 0,
                BestScore = resultsList.Any() ? resultsList.Max(sr => sr.Percentage) : 0,
                WorstScore = resultsList.Any() ? resultsList.Min(sr => sr.Percentage) : 0
            };

            // Получаем уроки для результатов
            var lessonIds = resultsList.Select(r => r.AudioLessonId).Distinct().ToList();
            var lessons = await _context.AudioLessons
                .Where(l => lessonIds.Contains(l.Id))
                .ToDictionaryAsync(l => l.Id, l => new { l.Title, l.Description });

            // Создаем DTO
            var results = resultsList.Select(r => new StudentResultCompactDto
            {
                Id = r.Id,
                AudioLessonId = r.AudioLessonId,
                LessonTitle = lessons.ContainsKey(r.AudioLessonId) ? lessons[r.AudioLessonId].Title : "Неизвестный урок",
                LessonDescription = lessons.ContainsKey(r.AudioLessonId) ? lessons[r.AudioLessonId].Description : null,
                StudentId = r.StudentId,
                StudentName = r.StudentName,
                StudentGroup = r.StudentGroup,
                TotalScore = r.TotalScore,
                MaxPossibleScore = r.MaxPossibleScore,
                Percentage = r.Percentage,
                Grade = r.GetGrade(),
                GradeText = GetGradeText(r.GetGrade()),
                TimeSpentSeconds = r.TimeSpentSeconds,
                TimeSpentFormatted = r.GetFormattedTimeSpent(),
                CompletedDate = r.CompletedDate,
                IsPassed = r.Percentage >= 60,
                PerformanceLevel = r.GetPerformanceLevel()
            }).ToList();

            var response = new StudentResultsResponse
            {
                Results = results,
                Statistics = stats,
                TotalCount = results.Count
            };

            return Ok(response);
        }

        // GET: api/studentresults/mine - Для студента: свои результаты
        [HttpGet("mine")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<IEnumerable<StudentResultCompactDto>>> GetMyResults()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || string.IsNullOrEmpty(currentUser.StudentId))
                return Unauthorized(new { message = "Студент не найден" });

            var results = await _context.StudentResults
                .Where(sr => sr.StudentId == currentUser.StudentId)
                .Include(sr => sr.AudioLesson)
                .OrderByDescending(sr => sr.CompletedDate)
                .ToListAsync();

            if (!results.Any())
                return NotFound(new { message = "Результаты не найдены" });

            var resultDtos = results.Select(r => new StudentResultCompactDto
            {
                Id = r.Id,
                AudioLessonId = r.AudioLessonId,
                LessonTitle = r.AudioLesson?.Title ?? "Неизвестный урок",
                LessonDescription = r.AudioLesson?.Description,
                StudentId = r.StudentId,
                StudentName = r.StudentName,
                StudentGroup = r.StudentGroup,
                TotalScore = r.TotalScore,
                MaxPossibleScore = r.MaxPossibleScore,
                Percentage = r.Percentage,
                Grade = r.GetGrade(),
                GradeText = GetGradeText(r.GetGrade()),
                TimeSpentSeconds = r.TimeSpentSeconds,
                TimeSpentFormatted = r.GetFormattedTimeSpent(),
                CompletedDate = r.CompletedDate,
                IsPassed = r.Percentage >= 60,
                PerformanceLevel = r.GetPerformanceLevel()
            }).ToList();

            return Ok(resultDtos);
        }

        // GET: api/studentresults/5 - С проверкой прав
        [HttpGet("{id}")]
        public async Task<ActionResult<StudentResultDetailResponse>> GetStudentResult(int id)
        {
            var studentResult = await _context.StudentResults
                .Include(sr => sr.AudioLesson)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (studentResult == null)
            {
                return NotFound(new { message = "Student result not found" });
            }

            // Проверка прав доступа
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null)
            {
                var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
                var isTeacher = await _userManager.IsInRoleAsync(currentUser, "Teacher");
                var isStudent = await _userManager.IsInRoleAsync(currentUser, "Student");

                // Если студент пытается получить не свой результат
                if (isStudent && currentUser.StudentId != studentResult.StudentId)
                    return Forbid("Вы можете просматривать только свои результаты");
            }

            // Получаем вопросы для этого урока
            var questions = await _context.Questions
                .Where(q => q.AudioLessonId == studentResult.AudioLessonId)
                .OrderBy(q => q.AudioTimestamp)
                .ToListAsync();

            // Получаем ответы студента
            var studentAnswers = studentResult.GetStudentAnswers();

            // Создаем детализированный отчет
            var detailedReport = new List<QuestionDetail>();
            foreach (var question in questions)
            {
                studentAnswers.TryGetValue(question.Id, out var studentAnswer);

                var result = question.CheckAnswer(studentAnswer ?? "");

                detailedReport.Add(new QuestionDetail
                {
                    QuestionId = question.Id,
                    QuestionText = question.QuestionText,
                    Type = question.Type.ToString(),
                    StudentAnswer = studentAnswer,
                    IsCorrect = result.IsCorrect,
                    CorrectAnswer = question.CorrectAnswer,
                    Explanation = question.Explanation,
                    PointsEarned = result.ScoreEarned,
                    MaxPoints = question.Points,
                    AudioTimestamp = question.AudioTimestamp,
                    FormattedTimestamp = question.GetFormattedTimestamp()
                });
            }

            // Получаем статистику ответов
            var statistics = new AnswerStatistics
            {
                CorrectCount = detailedReport.Count(r => r.IsCorrect),
                TotalCount = detailedReport.Count,
                Percentage = detailedReport.Count > 0
                    ? Math.Round((double)detailedReport.Count(r => r.IsCorrect) / detailedReport.Count * 100, 2)
                    : 0
            };

            // Получаем текстовое описание оценки
            var gradeNumber = studentResult.GetGrade();
            var gradeDescription = GetGradeText(gradeNumber);

            var response = new StudentResultDetailResponse
            {
                Id = studentResult.Id,
                LessonId = studentResult.AudioLessonId,
                LessonTitle = studentResult.AudioLesson?.Title ?? "Неизвестный урок",
                StudentId = studentResult.StudentId,
                StudentName = studentResult.StudentName,
                StudentGroup = studentResult.StudentGroup,
                TotalScore = studentResult.TotalScore,
                MaxPossibleScore = studentResult.MaxPossibleScore,
                Percentage = studentResult.Percentage,
                Grade = gradeNumber,
                GradeText = gradeDescription,
                TimeSpentSeconds = studentResult.TimeSpentSeconds,
                TimeSpentFormatted = studentResult.GetFormattedTimeSpent(),
                CompletedDate = studentResult.CompletedDate,
                IsPassed = studentResult.Percentage >= 60,
                PerformanceLevel = studentResult.GetPerformanceLevel(),
                Recommendation = studentResult.GetRecommendation(),
                Questions = detailedReport,
                Statistics = statistics,
                TopicsForReview = studentResult.GetTopicsForReview()
            };

            return Ok(response);
        }

        // POST: api/studentresults
        [HttpPost]
        [Authorize]
        public async Task<ActionResult<StudentResultCompactDto>> CreateStudentResult(StudentResultRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Получаем текущего пользователя
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null)
            {
                var isStudent = await _userManager.IsInRoleAsync(currentUser, "Student");

                // Если студент отправляет результат, проверяем что он отправляет свой ID
                if (isStudent && currentUser.StudentId != request.StudentId)
                    return Forbid("Вы можете отправлять только свои результаты");
            }

            // Получаем урок и вопросы
            var lesson = await _context.AudioLessons.FindAsync(request.AudioLessonId);
            if (lesson == null)
            {
                return BadRequest(new { message = "Lesson not found" });
            }

            var questions = await _context.Questions
                .Where(q => q.AudioLessonId == request.AudioLessonId)
                .ToListAsync();

            // Создаем объект StudentResult
            var studentResult = new StudentResult
            {
                AudioLessonId = request.AudioLessonId,
                StudentId = request.StudentId,
                StudentName = request.StudentName,
                StudentGroup = request.StudentGroup,
                TimeSpentSeconds = request.TimeSpentSeconds,
                AnswersJson = JsonSerializer.Serialize(request.Answers),
                CompletedDate = DateTime.Now
            };

            // Рассчитываем результаты
            studentResult.CalculateResults(lesson, questions, request.Answers);

            _context.StudentResults.Add(studentResult);
            await _context.SaveChangesAsync();

            // Возвращаем DTO
            var resultDto = new StudentResultCompactDto
            {
                Id = studentResult.Id,
                AudioLessonId = studentResult.AudioLessonId,
                LessonTitle = lesson.Title,
                LessonDescription = lesson.Description,
                StudentId = studentResult.StudentId,
                StudentName = studentResult.StudentName,
                StudentGroup = studentResult.StudentGroup,
                TotalScore = studentResult.TotalScore,
                MaxPossibleScore = studentResult.MaxPossibleScore,
                Percentage = studentResult.Percentage,
                Grade = studentResult.GetGrade(),
                GradeText = GetGradeText(studentResult.GetGrade()),
                TimeSpentSeconds = studentResult.TimeSpentSeconds,
                TimeSpentFormatted = studentResult.GetFormattedTimeSpent(),
                CompletedDate = studentResult.CompletedDate,
                IsPassed = studentResult.Percentage >= 60,
                PerformanceLevel = studentResult.GetPerformanceLevel()
            };

            return CreatedAtAction(nameof(GetStudentResult), new { id = studentResult.Id }, resultDto);
        }

        // PUT: api/studentresults/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> UpdateStudentResult(int id, StudentResultRequest request)
        {
            var studentResult = await _context.StudentResults.FindAsync(id);
            if (studentResult == null)
            {
                return NotFound(new { message = "Student result not found" });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Пересчитываем результаты при изменении
            var lesson = await _context.AudioLessons.FindAsync(request.AudioLessonId);
            var questions = await _context.Questions
                .Where(q => q.AudioLessonId == request.AudioLessonId)
                .ToListAsync();

            studentResult.AudioLessonId = request.AudioLessonId;
            studentResult.StudentId = request.StudentId;
            studentResult.StudentName = request.StudentName;
            studentResult.StudentGroup = request.StudentGroup;
            studentResult.TimeSpentSeconds = request.TimeSpentSeconds;
            studentResult.AnswersJson = JsonSerializer.Serialize(request.Answers);
            studentResult.CalculateResults(lesson, questions, request.Answers);

            _context.Entry(studentResult).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Student result updated successfully" });
        }

        // DELETE: api/studentresults/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> DeleteStudentResult(int id)
        {
            var studentResult = await _context.StudentResults.FindAsync(id);
            if (studentResult == null)
            {
                return NotFound(new { message = "Student result not found" });
            }

            _context.StudentResults.Remove(studentResult);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Student result deleted successfully" });
        }

        // GET: api/studentresults/statistics - Только для админа/учителя
        [HttpGet("statistics")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<ActionResult<StatisticsResponse>> GetStatistics()
        {
            var results = await _context.StudentResults
                .ToListAsync();

            if (!results.Any())
            {
                return Ok(new { message = "No data available for statistics" });
            }

            // Общая статистика
            var totalStats = new TotalStatistics
            {
                TotalAttempts = results.Count,
                AverageScore = Math.Round(results.Average(r => r.Percentage), 2),
                BestScore = results.Max(r => r.Percentage),
                WorstScore = results.Min(r => r.Percentage),
                TotalStudents = results.Select(r => r.StudentId).Distinct().Count(),
                AverageTimeSpent = Math.Round(results.Average(r => r.TimeSpentSeconds) / 60, 1)
            };

            // Статистика по урокам
            var lessons = await _context.AudioLessons.ToListAsync();
            var lessonStats = new List<LessonStatistics>();

            foreach (var lesson in lessons)
            {
                var lessonResults = results.Where(r => r.AudioLessonId == lesson.Id).ToList();
                if (lessonResults.Any())
                {
                    lessonStats.Add(new LessonStatistics
                    {
                        LessonId = lesson.Id,
                        LessonTitle = lesson.Title,
                        AttemptsCount = lessonResults.Count,
                        AverageScore = Math.Round(lessonResults.Average(r => r.Percentage), 2),
                        BestScore = lessonResults.Max(r => r.Percentage),
                        CompletionRate = lessonResults.Count(r => r.Percentage >= 60) / (double)lessonResults.Count * 100
                    });
                }
            }

            // Статистика по студентам
            var studentStats = results
                .GroupBy(r => r.StudentId)
                .Select(g => new StudentStatistics
                {
                    StudentId = g.Key,
                    StudentName = g.First().StudentName ?? "Unknown Student",
                    AttemptsCount = g.Count(),
                    AverageScore = Math.Round(g.Average(r => r.Percentage), 2),
                    BestScore = g.Max(r => r.Percentage),
                    LastAttempt = g.Max(r => r.CompletedDate)
                })
                .OrderByDescending(s => s.AverageScore)
                .Take(10)
                .ToList();

            var response = new StatisticsResponse
            {
                TotalStatistics = totalStats,
                LessonStatistics = lessonStats,
                StudentStatistics = studentStats
            };

            return response;
        }

        // GET: api/studentresults/my-statistics - Для студента
        [HttpGet("my-statistics")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<object>> GetMyStatistics()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || string.IsNullOrEmpty(currentUser.StudentId))
                return Unauthorized(new { message = "Студент не найден" });

            var results = await _context.StudentResults
                .Where(sr => sr.StudentId == currentUser.StudentId)
                .ToListAsync();

            if (!results.Any())
            {
                return Ok(new { message = "Статистика не найдена" });
            }

            var statistics = new
            {
                StudentName = currentUser.FullName,
                StudentGroup = currentUser.StudentGroup,
                TotalAttempts = results.Count,
                AverageScore = Math.Round(results.Average(r => r.Percentage), 2),
                BestScore = results.Max(r => r.Percentage),
                WorstScore = results.Min(r => r.Percentage),
                AverageTimePerTest = Math.Round(results.Average(r => r.TimeSpentSeconds) / 60, 1),
                TotalTimeSpent = TimeSpan.FromSeconds(results.Sum(r => r.TimeSpentSeconds)).ToString(@"hh\:mm\:ss"),
                PassedTests = results.Count(r => r.Percentage >= 60),
                FailedTests = results.Count(r => r.Percentage < 60),
                SuccessRate = Math.Round((double)results.Count(r => r.Percentage >= 60) / results.Count * 100, 2),
                LessonsCompleted = results.Select(r => r.AudioLessonId).Distinct().Count()
            };

            return Ok(statistics);
        }

        private bool StudentResultExists(int id)
        {
            return _context.StudentResults.Any(e => e.Id == id);
        }

        private string GetGradeText(int grade)
        {
            return grade switch
            {
                5 => "Отлично",
                4 => "Хорошо",
                3 => "Удовлетворительно",
                2 => "Неудовлетворительно",
                1 => "Плохо",
                _ => "Не определено"
            };
        }
    }

    // Request and Response models
    public class StudentResultRequest
    {
        public int AudioLessonId { get; set; }
        [Required]
        public string StudentId { get; set; }
        public string StudentName { get; set; }
        public string StudentGroup { get; set; }
        public int TimeSpentSeconds { get; set; }
        [Required]
        public Dictionary<int, string> Answers { get; set; }
    }

    public class StudentResultsResponse
    {
        public List<StudentResultCompactDto> Results { get; set; }
        public object Statistics { get; set; }
        public int TotalCount { get; set; }
    }

    public class StudentResultCompactDto
    {
        public int Id { get; set; }
        public int AudioLessonId { get; set; }
        public string LessonTitle { get; set; }
        public string LessonDescription { get; set; }
        public string StudentId { get; set; }
        public string StudentName { get; set; }
        public string StudentGroup { get; set; }
        public double TotalScore { get; set; }
        public double MaxPossibleScore { get; set; }
        public double Percentage { get; set; }
        public int Grade { get; set; }
        public string GradeText { get; set; }
        public int TimeSpentSeconds { get; set; }
        public string TimeSpentFormatted { get; set; }
        public DateTime CompletedDate { get; set; }
        public bool IsPassed { get; set; }
        public string PerformanceLevel { get; set; }
    }

    public class StudentResultDetailResponse
    {
        public int Id { get; set; }
        public int LessonId { get; set; }
        public string LessonTitle { get; set; }
        public string StudentId { get; set; }
        public string StudentName { get; set; }
        public string StudentGroup { get; set; }
        public double TotalScore { get; set; }
        public double MaxPossibleScore { get; set; }
        public double Percentage { get; set; }
        public int Grade { get; set; }
        public string GradeText { get; set; }
        public int TimeSpentSeconds { get; set; }
        public string TimeSpentFormatted { get; set; }
        public DateTime CompletedDate { get; set; }
        public bool IsPassed { get; set; }
        public string PerformanceLevel { get; set; }
        public string Recommendation { get; set; }
        public List<QuestionDetail> Questions { get; set; }
        public AnswerStatistics Statistics { get; set; }
        public List<string> TopicsForReview { get; set; }
    }

    public class StatisticsResponse
    {
        public TotalStatistics TotalStatistics { get; set; }
        public List<LessonStatistics> LessonStatistics { get; set; }
        public List<StudentStatistics> StudentStatistics { get; set; }
    }

    public class TotalStatistics
    {
        public int TotalAttempts { get; set; }
        public double AverageScore { get; set; }
        public double BestScore { get; set; }
        public double WorstScore { get; set; }
        public int TotalStudents { get; set; }
        public double AverageTimeSpent { get; set; }
    }

    public class LessonStatistics
    {
        public int LessonId { get; set; }
        public string LessonTitle { get; set; }
        public int AttemptsCount { get; set; }
        public double AverageScore { get; set; }
        public double BestScore { get; set; }
        public double CompletionRate { get; set; }
    }

    public class StudentStatistics
    {
        public string StudentId { get; set; }
        public string StudentName { get; set; }
        public int AttemptsCount { get; set; }
        public double AverageScore { get; set; }
        public double BestScore { get; set; }
        public DateTime LastAttempt { get; set; }
    }

    public class QuestionDetail
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; }
        public string Type { get; set; }
        public string StudentAnswer { get; set; }
        public bool IsCorrect { get; set; }
        public string CorrectAnswer { get; set; }
        public string Explanation { get; set; }
        public double PointsEarned { get; set; }
        public double MaxPoints { get; set; }
        public int AudioTimestamp { get; set; }
        public string FormattedTimestamp { get; set; }
    }

    public class AnswerStatistics
    {
        public int CorrectCount { get; set; }
        public int TotalCount { get; set; }
        public double Percentage { get; set; }
    }
}