using UnifiedDocumentViewer.Infrastructure.Persistence;
using UnifiedDocumentViewer.Application.SearchHistory;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<ISearchHistoryService, SearchHistoryService>();

var connectionString = builder.Configuration.GetConnectionString("DocumentViewer")
    ?? "Data Source=unified-documents.db";
builder.Services.AddDocumentViewerPersistence(connectionString);

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<DocumentViewerDbContext>();
    await dbContext.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
