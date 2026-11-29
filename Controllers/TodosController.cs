using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models;

namespace TodoApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class TodosController : ControllerBase
    {
        private readonly TodoDbContext _context;

        public TodosController(TodoDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Lấy danh sách công việc có hỗ trợ tìm kiếm, lọc trạng thái và phân trang.
        /// </summary>
        /// <param name="search">Từ khóa tìm kiếm theo tiêu đề hoặc mô tả.</param>
        /// <param name="status">Trạng thái hoàn thành (true/false). Bỏ trống để lấy tất cả.</param>
        /// <param name="page">Số trang hiện tại (mặc định = 1).</param>
        /// <param name="pageSize">Số bản ghi mỗi trang (mặc định = 10).</param>
        /// <returns>Danh sách công việc kèm thông tin phân trang.</returns>
        /// <response code="200">Trả về danh sách công việc thành công.</response>
        [HttpGet]
        [ProducesResponseType(typeof(PagedResponse<TodoItem>), StatusCodes.Status200OK)]
        public async Task<ActionResult<PagedResponse<TodoItem>>> GetTodos(
            [FromQuery] string? search = null,
            [FromQuery] bool? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            IQueryable<TodoItem> query = _context.Todos.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                string keyword = search.Trim().ToLower();
                query = query.Where(t =>
                    t.Title.ToLower().Contains(keyword) ||
                    (t.Description != null && t.Description.ToLower().Contains(keyword)));
            }

            if (status.HasValue)
            {
                query = query.Where(t => t.IsCompleted == status.Value);
            }

            int totalRecords = await query.CountAsync();
            int totalPages = totalRecords == 0 ? 0 : (int)Math.Ceiling(totalRecords / (double)pageSize);

            List<TodoItem> items = await query
                .OrderByDescending(t => t.CreatedAt)
                .ThenBy(t => t.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var response = new PagedResponse<TodoItem>
            {
                CurrentPage = page,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages,
                Data = items
            };

            return Ok(response);
        }

        /// <summary>
        /// Lấy chi tiết một công việc theo ID.
        /// </summary>
        /// <param name="id">ID của công việc.</param>
        /// <returns>Thông tin chi tiết công việc.</returns>
        /// <response code="200">Tìm thấy công việc.</response>
        /// <response code="404">Không tìm thấy công việc với ID tương ứng.</response>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(TodoItem), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<TodoItem>> GetTodoById(int id)
        {
            var todo = await _context.Todos.FindAsync(id);
            if (todo is null)
            {
                return NotFound(new { message = $"Không tìm thấy công việc với ID = {id}." });
            }

            return Ok(todo);
        }

        /// <summary>
        /// Thêm mới một công việc.
        /// </summary>
        /// <param name="dto">Dữ liệu công việc cần tạo.</param>
        /// <returns>Công việc vừa được tạo kèm đường dẫn truy cập.</returns>
        /// <response code="201">Tạo công việc thành công.</response>
        /// <response code="400">Dữ liệu đầu vào không hợp lệ.</response>
        [HttpPost]
        [ProducesResponseType(typeof(TodoItem), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<TodoItem>> CreateTodo([FromBody] TodoCreateDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Title))
            {
                return BadRequest(new { message = "Tiêu đề công việc (Title) không được để trống." });
            }

            var todo = new TodoItem
            {
                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim(),
                IsCompleted = dto.IsCompleted,
                CreatedAt = DateTime.UtcNow
            };

            _context.Todos.Add(todo);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTodoById), new { id = todo.Id }, todo);
        }

        /// <summary>
        /// Cập nhật thông tin công việc theo ID.
        /// </summary>
        /// <param name="id">ID của công việc cần cập nhật.</param>
        /// <param name="dto">Dữ liệu cập nhật.</param>
        /// <returns>Không có nội dung trả về nếu cập nhật thành công.</returns>
        /// <response code="204">Cập nhật thành công.</response>
        /// <response code="404">Không tìm thấy công việc với ID tương ứng.</response>
        [HttpPut("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateTodo(int id, [FromBody] TodoUpdateDto dto)
        {
            var todo = await _context.Todos.FindAsync(id);
            if (todo is null)
            {
                return NotFound(new { message = $"Không tìm thấy công việc với ID = {id}." });
            }

            if (string.IsNullOrWhiteSpace(dto.Title))
            {
                return BadRequest(new { message = "Tiêu đề công việc (Title) không được để trống." });
            }

            todo.Title = dto.Title.Trim();
            todo.Description = dto.Description?.Trim();
            todo.IsCompleted = dto.IsCompleted;

            await _context.SaveChangesAsync();
            return NoContent();
        }

        /// <summary>
        /// Xóa một công việc theo ID.
        /// </summary>
        /// <param name="id">ID của công việc cần xóa.</param>
        /// <returns>Không có nội dung trả về nếu xóa thành công.</returns>
        /// <response code="204">Xóa công việc thành công.</response>
        /// <response code="404">Không tìm thấy công việc với ID tương ứng.</response>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteTodo(int id)
        {
            var todo = await _context.Todos.FindAsync(id);
            if (todo is null)
            {
                return NotFound(new { message = $"Không tìm thấy công việc với ID = {id}." });
            }

            _context.Todos.Remove(todo);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}