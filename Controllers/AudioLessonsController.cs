using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MvcEnglishListening.Data;
using MvcEnglishListening.Models;

namespace MvcEnglishListening.Controllers
{
    [ApiController] // Добавляем атрибут ApiController
    [Route("api/[controller]")] // Добавляем маршрут для API
    [Authorize]
    public class AudioLessonsController : ControllerBase // Изменяем на ControllerBase
    {
        private readonly MvcEnglishListeningContext _context;

        public AudioLessonsController(MvcEnglishListeningContext context)
        {
            _context = context;
        }

        // GET: api/audiolessons
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<AudioLesson>>> GetAudioLessons()
        {
            return await _context.AudioLessons.ToListAsync();
        }

        // GET: api/audiolessons/5
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<ActionResult<AudioLesson>> GetAudioLesson(int id)
        {
            var audioLesson = await _context.AudioLessons
                .Include(al => al.Questions)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (audioLesson == null)
            {
                return NotFound();
            }

            return audioLesson;
        }

        // POST: api/audiolessons
        [HttpPost]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<ActionResult<AudioLesson>> CreateAudioLesson(AudioLesson audioLesson)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            _context.AudioLessons.Add(audioLesson);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetAudioLesson), new { id = audioLesson.Id }, audioLesson);
        }

        // PUT: api/audiolessons/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> UpdateAudioLesson(int id, AudioLesson audioLesson)
        {
            if (id != audioLesson.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            _context.Entry(audioLesson).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!AudioLessonExists(id))
                {
                    return NotFound();
                }
                else
                {
                    throw;
                }
            }

            return NoContent();
        }

        // DELETE: api/audiolessons/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Teacher")]
        public async Task<IActionResult> DeleteAudioLesson(int id)
        {
            var audioLesson = await _context.AudioLessons.FindAsync(id);
            if (audioLesson == null)
            {
                return NotFound();
            }

            _context.AudioLessons.Remove(audioLesson);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private bool AudioLessonExists(int id)
        {
            return _context.AudioLessons.Any(e => e.Id == id);
        }
    }
}