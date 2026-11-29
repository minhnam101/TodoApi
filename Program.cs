using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using TodoApi.Data;
using TodoApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<TodoDbContext>(opt =>
    opt.UseInMemoryDatabase("TodoListDb"));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "ToDo REST API",
        Description = "API quản lý danh sách công việc hỗ trợ tìm kiếm, lọc và phân trang."
    });

    var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TodoDbContext>();
    if (!db.Todos.Any())
    {
        db.Todos.AddRange(
            new TodoItem { Title = "Học ASP.NET Core Web API", Description = "Hoàn thành CRUD và Swagger", IsCompleted = true },
            new TodoItem { Title = "Viết unit test cho TodosController", Description = "Kiểm tra status code 200/201/204/404", IsCompleted = false },
            new TodoItem { Title = "Tối ưu phân trang và lọc", Description = "Dùng IQueryable Skip/Take", IsCompleted = false }
        );
        db.SaveChanges();
    }
}

    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "ToDo REST API v1");
        c.RoutePrefix = "swagger";
    });

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();