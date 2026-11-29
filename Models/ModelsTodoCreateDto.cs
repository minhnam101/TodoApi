namespace TodoApi.Models
{
    public class TodoCreateDto
    {
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsCompleted { get; set; } = false;
    }
}