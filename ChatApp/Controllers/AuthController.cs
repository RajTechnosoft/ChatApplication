using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using YourProject.Data;
using YourProject.Models;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Linq;

namespace ChatApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AuthController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/Auth/register
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] UserRegisterReq req)
        {
            if (await _context.Users.AnyAsync(u => u.Email == req.Email))
                return BadRequest("Email already registered.");

            var user = new User
            {
                Username = req.Username,
                Email = req.Email,
                Password = HashPassword(req.Password)
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var resp = new UserRegisterResp
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email
            };

            return Ok(resp);
        }

        // POST: api/Auth/login
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] UserLoginReq req)
        {
            var hashedPwd = HashPassword(req.Password);
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == req.Email && u.Password == hashedPwd);

            if (user == null)
                return Unauthorized("Invalid credentials...");

            user.IsOnline = true;
            await _context.SaveChangesAsync();

            var resp = new UserLoginRes
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                IsOnline = user.IsOnline
            };

            return Ok(resp);
        }

        [HttpGet("messages")]
        public async Task<IActionResult> GetMessages([FromQuery] GetUserReq getUserReq)
        {
            var messages = await _context.Messages
     .Where(m =>
         (m.SenderUserId == getUserReq.SenderId && m.ReceiverUserId == getUserReq.RecieverId) ||
         (m.SenderUserId == getUserReq.RecieverId && m.ReceiverUserId == getUserReq.SenderId)
     )
     .OrderBy(m => m.Timestamp)
     .ToListAsync();
            return Ok(messages);
        }

        // GET: api/Auth/unread-messages?senderId={senderId}&receiverId={receiverId}
        [HttpGet("unread-messages")]
        public async Task<IActionResult> GetUnreadMessages([FromQuery] string senderId, [FromQuery] string receiverId)
        {
            var messages = await _context.Messages
                .Where(m => m.SenderUserId == senderId && m.ReceiverUserId == receiverId && !m.IsRead)
                .OrderBy(m => m.Timestamp)
                .ToListAsync();

            return Ok(messages);
        }
        [HttpPost("users")]
        public async Task<IActionResult>Users([FromBody] UserRequestModel user)
        {
            var loggedInUserId = user.Id;// get from token/session
             var users = await _context.Users
            .Where(u => u.Id != loggedInUserId)
            .Select(u => new { u.Id, u.Username, u.IsOnline })
            .ToListAsync();
            return Ok(users);
            }

        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(password);
                var hash = sha256.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }
       
    }
}




