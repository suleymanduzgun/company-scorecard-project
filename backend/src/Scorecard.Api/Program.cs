using Scorecard.Api.Endpoints;
using Scorecard.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddInfrastructure();

var app = builder.Build();

app.UseExceptionHandler();

app.MapHealthEndpoints();

app.Run();

public partial class Program;
