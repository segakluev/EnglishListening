using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MvcEnglishListening.Data;
using MvcEnglishListening.Models;
using System.Text.Json;

namespace MvcEnglishListening.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly MvcEnglishListeningContext _context;
        private readonly UserManager<User> _userManager;

        public ReportsController(MvcEnglishListeningContext context,
            UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: api/reports/overall - Только для админа/учителя
        [HttpGet("overall")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> GetOverallReport(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var query = _context.StudentResults
                .Include(sr => sr.AudioLesson)
                .AsQueryable();

            if (startDate.HasValue)
                query = query.Where(sr => sr.CompletedDate >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(sr => sr.CompletedDate <= endDate.Value.AddDays(1));

            var results = await query.ToListAsync();

            var report = new
            {
                TotalAttempts = results.Count,
                UniqueStudents = results.Select(r => r.StudentId).Distinct().Count(),
                AverageScore = results.Any() ? Math.Round(results.Average(r => r.Percentage), 2) : 0,
                AverageTimeSpent = results.Any() ? Math.Round(results.Average(r => r.TimeSpentSeconds) / 60, 1) : 0,
                CompletionRate = results.Any() ? Math.Round((double)results.Count(r => r.Percentage >= 60) / results.Count * 100, 2) : 0,
                Lessons = results.GroupBy(r => r.AudioLesson)
                    .Select(g => new
                    {
                        LessonId = g.Key.Id,
                        LessonTitle = g.Key.Title,
                        Attempts = g.Count(),
                        AverageScore = Math.Round(g.Average(r => r.Percentage), 2)
                    })
                    .OrderByDescending(l => l.Attempts)
                    .ToList()
            };

            return Ok(report);
        }

        // GET: api/reports/student/STU001 - С проверкой прав
        [HttpGet("student/{studentId}")]
        public async Task<IActionResult> GetStudentReport(string studentId)
        {
            // Получаем текущего пользователя
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized(new { message = "Пользователь не найден" });

            // Проверяем роли
            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
            var isTeacher = await _userManager.IsInRoleAsync(currentUser, "Teacher");
            var isStudent = await _userManager.IsInRoleAsync(currentUser, "Student");

            // Если студент пытается получить не свой отчет
            if (isStudent && currentUser.StudentId != studentId)
                return Forbid("Вы можете просматривать только свои отчеты");

            // Если пользователь не является ни админом, ни учителем, ни студентом (своим отчетом)
            if (!isAdmin && !isTeacher && !(isStudent && currentUser.StudentId == studentId))
                return Forbid("У вас нет прав для просмотра этого отчета");

            // Получаем результаты
            var results = await _context.StudentResults
                .Where(sr => sr.StudentId == studentId)
                .Include(sr => sr.AudioLesson)
                .OrderByDescending(sr => sr.CompletedDate)
                .ToListAsync();

            if (!results.Any())
                return NotFound(new { message = "Результаты не найдены для этого студента" });

            var student = await _context.Users
                .FirstOrDefaultAsync(u => u.StudentId == studentId);

            var report = new
            {
                StudentId = studentId,
                StudentName = student?.FullName ?? "Неизвестный студент",
                StudentGroup = student?.StudentGroup,
                TotalAttempts = results.Count,
                AverageScore = Math.Round(results.Average(r => r.Percentage), 2),
                BestScore = results.Max(r => r.Percentage),
                TotalTimeSpent = TimeSpan.FromSeconds(results.Sum(r => r.TimeSpentSeconds)).ToString(@"hh\:mm\:ss"),
                Progress = results.GroupBy(r => r.AudioLesson)
                    .Select(g => new
                    {
                        LessonId = g.Key.Id,
                        LessonTitle = g.Key.Title,
                        Attempts = g.Count(),
                        BestScore = g.Max(r => r.Percentage),
                        LastAttempt = g.Max(r => r.CompletedDate)
                    })
                    .ToList()
            };

            return Ok(report);
        }

        // GET: api/reports/lesson/5 - Только для админа/учителя
        [HttpGet("lesson/{lessonId}")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> GetLessonReport(int lessonId)
        {
            var lesson = await _context.AudioLessons
                .Include(l => l.Questions)
                .FirstOrDefaultAsync(l => l.Id == lessonId);

            if (lesson == null)
                return NotFound(new { message = "Урок не найден" });

            var results = await _context.StudentResults
                .Where(sr => sr.AudioLessonId == lessonId)
                .ToListAsync();

            var report = new
            {
                LessonId = lesson.Id,
                LessonTitle = lesson.Title,
                Level = lesson.Level.ToString(),
                TotalAttempts = results.Count,
                AverageScore = results.Any() ? Math.Round(results.Average(r => r.Percentage), 2) : 0,
                SuccessRate = results.Any() ? Math.Round((double)results.Count(r => r.Percentage >= 60) / results.Count * 100, 2) : 0,
                AverageTimeSpent = results.Any() ? Math.Round(results.Average(r => r.TimeSpentSeconds) / 60, 1) : 0,
                QuestionStatistics = lesson.Questions.Select(q => new
                {
                    QuestionId = q.Id,
                    QuestionText = q.QuestionText,
                    Type = q.Type.ToString(),
                    Points = q.Points,
                    SuccessRate = CalculateQuestionSuccessRate(q.Id, results)
                }).ToList()
            };

            return Ok(report);
        }

        // GET: api/reports/student-progress/STU001 - С проверкой прав
        [HttpGet("student-progress/{studentId}")]
        public async Task<IActionResult> GetStudentProgress(string studentId)
        {
            // Получаем текущего пользователя
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized(new { message = "Пользователь не найден" });

            // Проверяем роли
            var isAdmin = await _userManager.IsInRoleAsync(currentUser, "Admin");
            var isTeacher = await _userManager.IsInRoleAsync(currentUser, "Teacher");
            var isStudent = await _userManager.IsInRoleAsync(currentUser, "Student");

            // Если студент пытается получить не свой прогресс
            if (isStudent && currentUser.StudentId != studentId)
                return Forbid("Вы можете просматривать только свой прогресс");

            // Если пользователь не является ни админом, ни учителем, ни студентом (своим отчетом)
            if (!isAdmin && !isTeacher && !(isStudent && currentUser.StudentId == studentId))
                return Forbid("У вас нет прав для просмотра этого прогресса");

            var progress = await _context.StudentResults
                .Where(sr => sr.StudentId == studentId)
                .Join(_context.AudioLessons,
                    result => result.AudioLessonId,
                    lesson => lesson.Id,
                    (result, lesson) => new
                    {
                        LessonId = lesson.Id,
                        LessonTitle = lesson.Title,
                        Level = lesson.Level,
                        Result = result.Percentage,
                        Date = result.CompletedDate,
                        TimeSpent = result.TimeSpentSeconds
                    })
                .GroupBy(x => x.LessonId)
                .Select(g => new
                {
                    LessonId = g.Key,
                    LessonTitle = g.First().LessonTitle,
                    Level = g.First().Level,
                    Attempts = g.Count(),
                    BestScore = g.Max(x => x.Result),
                    AverageScore = Math.Round(g.Average(x => x.Result), 2),
                    AverageTime = Math.Round(g.Average(x => x.TimeSpent) / 60, 1),
                    LastAttempt = g.Max(x => x.Date)
                })
                .OrderByDescending(x => x.LastAttempt)
                .ToListAsync();

            if (!progress.Any())
                return NotFound(new { message = "Данные о прогрессе не найдены для этого студента" });

            return Ok(progress);
        }

        // GET: api/reports/summary - Только для админа/учителя
        [HttpGet("summary")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> GetSummaryReport()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            var currentRole = currentUser?.Role;

            var totalLessons = await _context.AudioLessons.CountAsync();
            var totalQuestions = await _context.Questions.CountAsync();
            var totalResults = await _context.StudentResults.CountAsync();

            var report = new
            {
                TotalLessons = totalLessons,
                TotalQuestions = totalQuestions,
                TotalTestResults = totalResults,
                UserRole = currentRole,
                UserName = currentUser?.FullName
            };

            return Ok(report);
        }

        // GET: api/reports/lessons/popular - Только для админа/учителя
        [HttpGet("lessons/popular")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> GetPopularLessons()
        {
            var lessonStats = await _context.StudentResults
                .GroupBy(r => r.AudioLessonId)
                .Select(g => new
                {
                    LessonId = g.Key,
                    Attempts = g.Count(),
                    AverageScore = g.Average(r => r.Percentage)
                })
                .OrderByDescending(x => x.Attempts)
                .Take(5)
                .ToListAsync();

            var result = new List<object>();

            foreach (var stat in lessonStats)
            {
                var lesson = await _context.AudioLessons
                    .Where(l => l.Id == stat.LessonId)
                    .Select(l => new { l.Title, l.Level })
                    .FirstOrDefaultAsync();

                if (lesson != null)
                {
                    result.Add(new
                    {
                        stat.LessonId,
                        lesson.Title,
                        lesson.Level,
                        stat.Attempts,
                        AverageScore = Math.Round(stat.AverageScore, 2)
                    });
                }
            }

            return Ok(result);
        }

        // НОВЫЕ МЕТОДЫ ДЛЯ СТУДЕНТОВ:

        // GET: api/reports/my-progress - Для студента: получить свой прогресс
        [HttpGet("my-progress")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> GetMyProgress()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || string.IsNullOrEmpty(currentUser.StudentId))
                return Unauthorized(new { message = "Студент не найден или не указан ID студента" });

            return await GetStudentProgress(currentUser.StudentId);
        }

        // GET: api/reports/my-results - Для студента: получить свои результаты
        [HttpGet("my-results")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> GetMyResults()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || string.IsNullOrEmpty(currentUser.StudentId))
                return Unauthorized(new { message = "Студент не найден или не указан ID студента" });

            var results = await _context.StudentResults
                .Where(sr => sr.StudentId == currentUser.StudentId)
                .Include(sr => sr.AudioLesson)
                .OrderByDescending(sr => sr.CompletedDate)
                .Select(sr => new
                {
                    sr.Id,
                    LessonTitle = sr.AudioLesson.Title,
                    sr.Percentage,
                    Grade = sr.GetGrade(),
                    GradeText = GetGradeText(sr.GetGrade()),
                    sr.CompletedDate,
                    sr.TimeSpentSeconds,
                    TimeSpentFormatted = sr.GetFormattedTimeSpent(),
                    IsPassed = sr.Percentage >= 60,
                    Recommendation = sr.GetRecommendation()
                })
                .ToListAsync();

            if (!results.Any())
                return NotFound(new { message = "Результаты не найдены" });

            return Ok(results);
        }

        // GET: api/reports/my-detailed-result/{id} - Для студента: детальный результат
        [HttpGet("my-detailed-result/{resultId}")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> GetMyDetailedResult(int resultId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || string.IsNullOrEmpty(currentUser.StudentId))
                return Unauthorized(new { message = "Студент не найден" });

            var result = await _context.StudentResults
                .Include(sr => sr.AudioLesson)
                .FirstOrDefaultAsync(sr => sr.Id == resultId && sr.StudentId == currentUser.StudentId);

            if (result == null)
                return NotFound(new { message = "Результат не найден или доступ запрещен" });

            // Получаем вопросы для этого урока
            var questions = await _context.Questions
                .Where(q => q.AudioLessonId == result.AudioLessonId)
                .OrderBy(q => q.AudioTimestamp)
                .ToListAsync();

            // Получаем ответы студента
            var studentAnswers = result.GetStudentAnswers();

            // Создаем детализированный отчет
            var detailedReport = new List<object>();
            var correctCount = 0;

            foreach (var question in questions)
            {
                studentAnswers.TryGetValue(question.Id, out var studentAnswer);
                var questionResult = question.CheckAnswer(studentAnswer ?? "");

                if (questionResult.IsCorrect) correctCount++;

                detailedReport.Add(new
                {
                    QuestionId = question.Id,
                    QuestionText = question.QuestionText,
                    Type = question.Type.ToString(),
                    StudentAnswer = studentAnswer ?? "Нет ответа",
                    IsCorrect = questionResult.IsCorrect,
                    CorrectAnswer = question.CorrectAnswer,
                    Explanation = questionResult.Explanation,
                    PointsEarned = questionResult.ScoreEarned,
                    MaxPoints = question.Points,
                    AudioTimestamp = question.AudioTimestamp,
                    FormattedTimestamp = question.GetFormattedTimestamp()
                });
            }

            return Ok(new
            {
                Result = new
                {
                    result.Id,
                    LessonTitle = result.AudioLesson.Title,
                    LessonDescription = result.AudioLesson.Description,
                    result.Percentage,
                    GradeNumber = result.GetGrade(),
                    GradeText = GetGradeText(result.GetGrade()),
                    result.TotalScore,
                    result.MaxPossibleScore,
                    TimeSpent = result.GetFormattedTimeSpent(),
                    result.CompletedDate,
                    IsPassed = result.Percentage >= 60,
                    PerformanceLevel = result.GetPerformanceLevel(),
                    Recommendation = result.GetRecommendation(),
                    CorrectAnswers = correctCount,
                    TotalQuestions = questions.Count,
                    Accuracy = questions.Count > 0 ? Math.Round((double)correctCount / questions.Count * 100, 2) : 0
                },
                DetailedReport = detailedReport,
                TopicsForReview = result.GetTopicsForReview()
            });
        }

        // GET: api/reports/my-statistics - Для студента: общая статистика
        [HttpGet("my-statistics")]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> GetMyStatistics()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null || string.IsNullOrEmpty(currentUser.StudentId))
                return Unauthorized(new { message = "Студент не найден" });

            var results = await _context.StudentResults
                .Where(sr => sr.StudentId == currentUser.StudentId)
                .Include(sr => sr.AudioLesson)
                .ToListAsync();

            if (!results.Any())
                return NotFound(new { message = "Статистика не найдена" });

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
                SuccessRate = Math.Round((double)results.Count(r => r.Percentage >= 60) / results.Count * 100, 2)
            };

            return Ok(statistics);
        }

        // Вспомогательные методы

        private double CalculateQuestionSuccessRate(int questionId, List<StudentResult> results)
        {
            var correctAnswers = 0;
            var totalAttempts = 0;

            foreach (var result in results)
            {
                var answers = JsonSerializer.Deserialize<Dictionary<int, string>>(result.AnswersJson ?? "{}");
                if (answers.ContainsKey(questionId))
                {
                    totalAttempts++;
                    var question = _context.Questions.Find(questionId);
                    if (question != null)
                    {
                        var questionResult = question.CheckAnswer(answers[questionId]);
                        if (questionResult.IsCorrect)
                            correctAnswers++;
                    }
                }
            }

            return totalAttempts > 0 ? Math.Round((double)correctAnswers / totalAttempts * 100, 2) : 0;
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
}