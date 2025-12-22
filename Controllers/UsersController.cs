using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MvcEnglishListening.Models;
using System.ComponentModel.DataAnnotations;

namespace MvcEnglishListening.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<UserRole> _roleManager;

        public UsersController(UserManager<User> userManager,
            RoleManager<UserRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // GET: api/users
        [HttpGet]
        public async Task<IActionResult> GetUsers([FromQuery] string role = null)
        {
            var query = _userManager.Users.AsQueryable();

            if (!string.IsNullOrEmpty(role))
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(role);
                query = query.Where(u => usersInRole.Select(ur => ur.Id).Contains(u.Id));
            }

            var users = await query
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    FullName = u.FullName,
                    Role = u.Role,
                    StudentId = u.StudentId,
                    StudentGroup = u.StudentGroup,
                    IsActive = u.IsActive,
                    CreatedDate = u.CreatedDate
                })
                .ToListAsync();

            return Ok(users);
        }

        // GET: api/users/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);

            return Ok(new
            {
                user.Id,
                user.Email,
                user.FullName,
                user.Role,
                user.StudentId,
                user.StudentGroup,
                user.IsActive,
                user.CreatedDate,
                Roles = roles
            });
        }

        // POST: api/users
        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Проверка роли
            var roleExists = await _roleManager.RoleExistsAsync(request.Role);
            if (!roleExists)
                return BadRequest(new { message = $"Role '{request.Role}' does not exist" });

            // Для роли Student проверяем StudentId
            if (request.Role == "Student")
            {
                if (string.IsNullOrEmpty(request.StudentId))
                {
                    return BadRequest(new { message = "Student ID is required for students" });
                }

                // Проверка уникальности StudentId для студентов
                var existingStudent = await _userManager.Users
                    .FirstOrDefaultAsync(u => u.StudentId == request.StudentId);
                if (existingStudent != null)
                    return BadRequest(new { message = "Student ID already exists" });
            }

            var user = new User
            {
                UserName = request.Email,
                Email = request.Email,
                FullName = request.FullName,
                Role = request.Role,
                StudentId = request.Role == "Student" ? request.StudentId : null,
                StudentGroup = request.Role == "Student" ? request.StudentGroup : null,
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            var result = await _userManager.CreateAsync(user, request.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, request.Role);
                return Ok(new { message = "User created successfully", userId = user.Id });
            }

            return BadRequest(result.Errors);
        }

        // PUT: api/users/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest request)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user == null)
                return NotFound();

            user.FullName = request.FullName ?? user.FullName;
            user.StudentId = request.StudentId ?? user.StudentId;
            user.StudentGroup = request.StudentGroup ?? user.StudentGroup;
            user.IsActive = request.IsActive ?? user.IsActive;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
                return Ok(new { message = "User updated successfully" });

            return BadRequest(result.Errors);
        }

        // DELETE: api/users/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var user = await _userManager.FindByIdAsync(id.ToString());

            if (user == null)
                return NotFound();

            var result = await _userManager.DeleteAsync(user);

            if (result.Succeeded)
                return Ok(new { message = "User deleted successfully" });

            return BadRequest(result.Errors);
        }

        // GET: api/users/roles
        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles()
        {
            var roles = await _roleManager.Roles
                .Select(r => new
                {
                    r.Name,
                    r.Description
                })
                .ToListAsync();

            return Ok(roles);
        }
    }

    public class UserDto
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string? StudentId { get; set; }
        public string? StudentGroup { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class CreateUserRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public string FullName { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 6)]
        public string Password { get; set; }

        [Required]
        public string Role { get; set; }

        // Делаем поля опциональными
        public string? StudentId { get; set; }
        public string? StudentGroup { get; set; }
    }

    public class UpdateUserRequest
    {
        public string? FullName { get; set; }
        public string? StudentId { get; set; }
        public string? StudentGroup { get; set; }
        public bool? IsActive { get; set; }
    }
}