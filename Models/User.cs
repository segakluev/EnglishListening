using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace MvcEnglishListening.Models
{
    public class User : IdentityUser<int>
    {
        [Display(Name = "Полное имя")]
        public string? FullName { get; set; }

        [Display(Name = "Роль")]
        public string? Role { get; set; }

        [Display(Name = "Дата создания")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Display(Name = "Активен")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "ID студента")]
        public string? StudentId { get; set; }

        [Display(Name = "Группа")]
        public string? StudentGroup { get; set; }

        // Навигационное свойство
        public virtual ICollection<StudentResult> Results { get; set; }
    }

    public class UserRole : IdentityRole<int>
    {
        public string? Description { get; set; }
    }
}