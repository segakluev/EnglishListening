using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MvcEnglishListening.Data;
using MvcEnglishListening.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace MvcEnglishListening.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class QuestionsController : ControllerBase
    {
        private readonly MvcEnglishListeningContext _context;
        private readonly UserManager<User> _userManager;

        public QuestionsController(MvcEnglishListeningContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: api/questions
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<LessonWithQuestionsDto>>> GetQuestionsGroupedByLesson()
        {
            var lessons = await _context.AudioLessons
                .Include(l => l.Questions)
                .OrderBy(l => l.Id)
                .ToListAsync();

            var result = lessons.Select(lesson => new LessonWithQuestionsDto
            {
                LessonId = lesson.Id,
                LessonTitle = lesson.Title,
                LessonDescription = lesson.Description,
                Category = lesson.Category,
                Level = lesson.Level,
                AudioFilePath = lesson.AudioFilePath,
                Transcript = lesson.Transcript,
                Vocabulary = lesson.GetVocabulary(),
                DurationSeconds = lesson.DurationSeconds,
                CreatedDate = lesson.CreatedDate,
                Questions = lesson.Questions.Select(q => new QuestionDto
                {
                    Id = q.Id,
                    QuestionText = q.QuestionText,
                    Type = q.Type,
                    Options = q.GetOptions(),
                    CorrectAnswer = q.CorrectAnswer,
                    Explanation = q.Explanation,
                    Points = q.Points,
                    AudioTimestamp = q.AudioTimestamp
                }).OrderBy(q => q.AudioTimestamp).ToList()
            }).ToList();

            return Ok(result);
        }

        // GET: api/questions/5
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<Question>> GetQuestion(int id)
        {
            var question = await _context.Questions
                .Include(q => q.AudioLesson)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (question == null)
            {
                return NotFound(new { message = "Question not found" });
            }

            return question;
        }

        // POST: api/questions
        [HttpPost]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<ActionResult<Question>> CreateQuestion(QuestionRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var question = new Question
            {
                AudioLessonId = request.AudioLessonId,
                QuestionText = request.QuestionText,
                Type = request.Type,
                CorrectAnswer = request.CorrectAnswer,
                Explanation = request.Explanation,
                Points = request.Points,
                AudioTimestamp = request.AudioTimestamp
            };

            // Обрабатываем варианты ответов в зависимости от типа вопроса
            if (request.Type == QuestionType.MultipleChoice ||
                request.Type == QuestionType.TrueFalse)
            {
                question.SetOptions(request.Options ?? new List<string>());
            }

            _context.Questions.Add(question);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetQuestion), new { id = question.Id }, question);
        }

        // PUT: api/questions/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> UpdateQuestion(int id, QuestionRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var question = await _context.Questions.FindAsync(id);
            if (question == null)
            {
                return NotFound(new { message = "Question not found" });
            }

            question.AudioLessonId = request.AudioLessonId;
            question.QuestionText = request.QuestionText;
            question.Type = request.Type;
            question.CorrectAnswer = request.CorrectAnswer;
            question.Explanation = request.Explanation;
            question.Points = request.Points;
            question.AudioTimestamp = request.AudioTimestamp;

            // Обрабатываем варианты ответов
            if (request.Type == QuestionType.MultipleChoice ||
                request.Type == QuestionType.TrueFalse)
            {
                question.SetOptions(request.Options ?? new List<string>());
            }
            else
            {
                question.OptionsJson = null;
            }

            _context.Entry(question).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Question updated successfully", question });
        }

        // DELETE: api/questions/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> DeleteQuestion(int id)
        {
            var question = await _context.Questions.FindAsync(id);
            if (question == null)
            {
                return NotFound(new { message = "Question not found" });
            }

            _context.Questions.Remove(question);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Question deleted successfully" });
        }

        // GET: api/questions/bylesson/5
        [HttpGet("bylesson/{lessonId}")]
        [AllowAnonymous]
        public async Task<ActionResult<LessonWithQuestionsDto>> GetQuestionsByLesson(int lessonId)
        {
            var lesson = await _context.AudioLessons
                .Include(l => l.Questions)
                .FirstOrDefaultAsync(l => l.Id == lessonId);

            if (lesson == null)
            {
                return NotFound(new { message = "Lesson not found" });
            }

            var result = new LessonWithQuestionsDto
            {
                LessonId = lesson.Id,
                LessonTitle = lesson.Title,
                LessonDescription = lesson.Description,
                Category = lesson.Category,
                Level = lesson.Level,
                AudioFilePath = lesson.AudioFilePath,
                Transcript = lesson.Transcript,
                Vocabulary = lesson.GetVocabulary(),
                DurationSeconds = lesson.DurationSeconds,
                CreatedDate = lesson.CreatedDate,
                Questions = lesson.Questions.Select(q => new QuestionDto
                {
                    Id = q.Id,
                    QuestionText = q.QuestionText,
                    Type = q.Type,
                    Options = q.GetOptions(),
                    CorrectAnswer = q.CorrectAnswer,
                    Explanation = q.Explanation,
                    Points = q.Points,
                    AudioTimestamp = q.AudioTimestamp
                }).OrderBy(q => q.AudioTimestamp).ToList()
            };

            return Ok(result);
        }

        // GET: api/questions/test/5
        [HttpGet("test/{lessonId}")]
        [AllowAnonymous]
        public async Task<ActionResult<TestResponseDto>> GetTestQuestions(int lessonId)
        {
            var lesson = await _context.AudioLessons
                .Include(l => l.Questions)
                .FirstOrDefaultAsync(l => l.Id == lessonId);

            if (lesson == null)
            {
                return NotFound(new { message = "Lesson not found" });
            }

            var testResponse = new TestResponseDto
            {
                Lesson = new LessonForTestDto
                {
                    Id = lesson.Id,
                    Title = lesson.Title,
                    Description = lesson.Description,
                    Category = lesson.Category,
                    Level = lesson.Level,
                    AudioFilePath = lesson.AudioFilePath,
                    DurationSeconds = lesson.DurationSeconds
                },
                Questions = lesson.Questions.Select(q => new TestQuestionDto
                {
                    Id = q.Id,
                    QuestionText = q.QuestionText,
                    Type = q.Type,
                    Options = q.GetOptions(),
                    Points = q.Points,
                    AudioTimestamp = q.AudioTimestamp
                }).OrderBy(q => q.AudioTimestamp).ToList()
            };

            return testResponse;
        }

        // POST: api/questions/submittest/5 - ТОЛЬКО для студентов
        [HttpPost("submittest/{lessonId}")]
        [Authorize(Roles = "Student")]
        public async Task<ActionResult<SubmitTestCompactResponse>> SubmitTest(int lessonId, [FromBody] TestSubmission submission)
        {
            // Отключаем валидацию для StudentId и StudentName, так как они заполняются автоматически
            ModelState.Remove("StudentId");
            ModelState.Remove("StudentName");

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Получаем текущего пользователя
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
                return Unauthorized(new { message = "Пользователь не найден" });

            // Проверяем, что пользователь действительно студент
            var isStudent = await _userManager.IsInRoleAsync(currentUser, "Student");
            if (!isStudent)
                return Forbid("Только студенты могут отправлять тесты");

            // Проверяем, что у студента есть StudentId
            if (string.IsNullOrEmpty(currentUser.StudentId))
                return BadRequest(new { message = "У студента не указан StudentId в профиле" });

            // Автоматически заполняем данные из профиля студента
            submission.StudentId = currentUser.StudentId;
            submission.StudentName = currentUser.FullName ?? "Студент";

            // Находим урок
            var lesson = await _context.AudioLessons.FindAsync(lessonId);
            if (lesson == null)
                return NotFound(new { message = "Урок не найден" });

            // Получаем вопросы для урока
            var questions = await _context.Questions
                .Where(q => q.AudioLessonId == lessonId)
                .ToListAsync();

            if (!questions.Any())
                return BadRequest(new { message = "Для этого урока нет вопросов" });

            // Обрабатываем ответы и создаем результаты
            var results = new List<QuestionResultCompactDto>();
            double totalScore = 0;
            double maxScore = questions.Sum(q => q.Points);

            foreach (var question in questions)
            {
                string? studentAnswer = null;
                bool hasAnswer = submission.Answers?.TryGetValue(question.Id, out studentAnswer) ?? false;

                var questionResult = question.CheckAnswer(studentAnswer ?? "");

                if (questionResult.IsCorrect)
                {
                    totalScore += questionResult.ScoreEarned;
                }

                results.Add(new QuestionResultCompactDto
                {
                    QuestionId = question.Id,
                    QuestionText = question.QuestionText,
                    IsCorrect = questionResult.IsCorrect,
                    ScoreEarned = questionResult.ScoreEarned,
                    Explanation = questionResult.Explanation,
                    CorrectAnswer = questionResult.CorrectAnswer,
                    StudentAnswer = studentAnswer ?? "Нет ответа",
                    QuestionType = question.Type.ToString()
                });
            }

            double percentage = maxScore > 0 ? Math.Round(totalScore / maxScore * 100, 2) : 0;

            // Создаем запись результата
            var studentResult = new StudentResult
            {
                AudioLessonId = lessonId,
                StudentId = currentUser.StudentId,
                StudentName = currentUser.FullName ?? "Студент",
                StudentGroup = currentUser.StudentGroup,
                TimeSpentSeconds = submission.TimeSpentSeconds,
                AnswersJson = JsonSerializer.Serialize(submission.Answers),
                CompletedDate = DateTime.Now
            };

            studentResult.CalculateResults(lesson, questions, submission.Answers);
            _context.StudentResults.Add(studentResult);
            await _context.SaveChangesAsync();

            // Возвращаем компактный ответ
            var response = new SubmitTestCompactResponse
            {
                LessonId = lesson.Id,
                LessonTitle = lesson.Title,
                Results = results,
                TotalScore = totalScore,
                MaxPossibleScore = maxScore,
                Percentage = percentage,
                Grade = studentResult.GetGrade(),
                GradeText = GetGradeText(studentResult.GetGrade()),
                IsPassed = percentage >= 60,
                StudentResultId = studentResult.Id,
                StudentId = currentUser.StudentId,
                StudentName = currentUser.FullName ?? "Студент",
                CompletedDate = studentResult.CompletedDate
            };

            return Ok(response);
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

        private bool QuestionExists(int id)
        {
            return _context.Questions.Any(e => e.Id == id);
        }
    }

    // Request models
    public class QuestionRequest
    {
        public int AudioLessonId { get; set; }
        public string QuestionText { get; set; }
        public QuestionType Type { get; set; }
        public List<string> Options { get; set; }
        public string CorrectAnswer { get; set; }
        public string Explanation { get; set; }
        public int Points { get; set; } = 1;
        public int AudioTimestamp { get; set; }
    }

    public class TestSubmission
    {
        [Required]
        public Dictionary<int, string> Answers { get; set; }

        // Сделаем поля nullable - они заполняются автоматически из профиля студента
        public string? StudentId { get; set; }
        public string? StudentName { get; set; }
        public int TimeSpentSeconds { get; set; } = 0;
    }

    public class SubmitTestCompactResponse
    {
        public int LessonId { get; set; }
        public string LessonTitle { get; set; }
        public List<QuestionResultCompactDto> Results { get; set; }
        public double TotalScore { get; set; }
        public double MaxPossibleScore { get; set; }
        public double Percentage { get; set; }
        public int Grade { get; set; }
        public string GradeText { get; set; }
        public bool IsPassed { get; set; }
        public int StudentResultId { get; set; }
        public string StudentId { get; set; }
        public string StudentName { get; set; }
        public DateTime CompletedDate { get; set; }
    }

    public class QuestionResultCompactDto
    {
        public int QuestionId { get; set; }
        public string QuestionText { get; set; }
        public bool IsCorrect { get; set; }
        public double ScoreEarned { get; set; }
        public string Explanation { get; set; }
        public string CorrectAnswer { get; set; }
        public string StudentAnswer { get; set; }
        public string QuestionType { get; set; }
    }

    public class LessonWithQuestionsDto
    {
        public int LessonId { get; set; }
        public string LessonTitle { get; set; }
        public string LessonDescription { get; set; }
        public string Category { get; set; }
        public DifficultyLevel Level { get; set; }
        public string AudioFilePath { get; set; }
        public string Transcript { get; set; }
        public Dictionary<string, string> Vocabulary { get; set; }
        public int DurationSeconds { get; set; }
        public DateTime CreatedDate { get; set; }
        public List<QuestionDto> Questions { get; set; } = new List<QuestionDto>();
    }

    public class QuestionDto
    {
        public int Id { get; set; }
        public string QuestionText { get; set; }
        public QuestionType Type { get; set; }
        public List<string> Options { get; set; }
        public string CorrectAnswer { get; set; }
        public string Explanation { get; set; }
        public int Points { get; set; }
        public int AudioTimestamp { get; set; }
    }

    public class TestResponseDto
    {
        public LessonForTestDto Lesson { get; set; }
        public List<TestQuestionDto> Questions { get; set; }
    }

    public class LessonForTestDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public DifficultyLevel Level { get; set; }
        public string AudioFilePath { get; set; }
        public int DurationSeconds { get; set; }
    }

    public class TestQuestionDto
    {
        public int Id { get; set; }
        public string QuestionText { get; set; }
        public QuestionType Type { get; set; }
        public List<string> Options { get; set; }
        public int Points { get; set; }
        public int AudioTimestamp { get; set; }
    }
}