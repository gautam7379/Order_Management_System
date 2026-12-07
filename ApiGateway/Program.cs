var builder = WebApplication.CreateBuilder(args);

builder.Services
	.AddReverseProxy()
	.LoadFromConfig(
		builder.Configuration.GetSection(
			"ReverseProxy"));

var app = builder.Build();

app.MapGet("/", () =>
{
	return Results.Ok(new
	{
		service = "Mini Order Management API Gateway",
		status = "Running"
	});
});

app.MapGet("/health", () =>
{
	return Results.Ok(new
	{
		status = "Healthy"
	});
});

app.MapReverseProxy();

app.Run();