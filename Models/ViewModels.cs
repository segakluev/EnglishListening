using System.ComponentModel.DataAnnotations;

namespace MvcEnglishListening.Models
{
    // Модель представления для Question
    public class QuestionViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Выберите аудиоурок")]
        [Display(Name = "Аудиоурок")]
        public int AudioLessonId { get; set; }

        [Required(ErrorMessage = "Введите текст вопроса")]
        [Display(Name = "Текст вопроса")]
        public string QuestionText { get; set; }

        [Required(ErrorMessage = "Выберите тип вопроса")]
        [Display(Name = "Тип вопроса")]
        public QuestionType Type { get; set; }

        [Display(Name = "Варианты ответов (по одному на строку)")]
        public string OptionsString { get; set; }

        [Required(ErrorMessage = "Введите правильный ответ")]
        [Display(Name = "Правильный ответ")]
        public string CorrectAnswer { get; set; }

        [Display(Name = "Объяснение ответа")]
        public string Explanation { get; set; }

        [Range(1, 10, ErrorMessage = "Баллы должны быть от 1 до 10")]
        [Display(Name = "Баллы за вопрос")]
        public int Points { get; set; } = 1;

        [Range(0, 3600, ErrorMessage = "Время должно быть от 0 до 3600 секунд")]
        [Display(Name = "Время в аудио (секунды)")]
        public int AudioTimestamp { get; set; }
    }

    // Модель представления для тестирования
    public class TestViewModel
    {
        public int LessonId { get; set; }
        public AudioLesson Lesson { get; set; }
        public List<Question> Questions { get; set; }
        public Dictionary<int, string> Answers { get; set; }
    }

    // Модель представления для статистики
    public class StatisticsViewModel
    {
        public int TotalAttempts { get; set; }
        public double AverageScore { get; set; }
        public double BestScore { get; set; }
        public double WorstScore { get; set; }
        public int TotalStudents { get; set; }
        public double AverageTimeSpent { get; set; }
    }
}