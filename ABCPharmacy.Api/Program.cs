using ABCPharmacy.Api.Models;
using ABCPharmacy.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .WithOrigins("http://localhost:5172", "https://localhost:7102")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.AddSingleton<PharmacyStore>();

var app = builder.Build();

app.UseCors();

app.MapGet("/api/medicines", async (string? search, PharmacyStore store) =>
{
    var medicines = await store.GetMedicinesAsync(search);
    return Results.Ok(medicines);
});

app.MapPost("/api/medicines", async (MedicineRequest request, PharmacyStore store) =>
{
    var validationMessage = ValidateMedicine(request);
    if (validationMessage is not null)
    {
        return Results.BadRequest(new { message = validationMessage });
    }

    var medicine = await store.AddMedicineAsync(request);
    return Results.Created($"/api/medicines/{medicine.Id}", medicine);
});

app.MapGet("/api/sales", async (PharmacyStore store) =>
{
    var sales = await store.GetSalesAsync();
    return Results.Ok(sales);
});

app.MapPost("/api/sales", async (SaleRequest request, PharmacyStore store) =>
{
    if (request.MedicineId <= 0 || request.Quantity <= 0)
    {
        return Results.BadRequest(new { message = "Select a medicine and enter a sale quantity greater than zero." });
    }

    var result = await store.RecordSaleAsync(request);
    return result.Success
        ? Results.Ok(result.Sale)
        : Results.BadRequest(new { message = result.ErrorMessage });
});

app.Run();

static string? ValidateMedicine(MedicineRequest request)
{
    if (string.IsNullOrWhiteSpace(request.FullName))
    {
        return "Medicine name is required.";
    }

    if (string.IsNullOrWhiteSpace(request.Brand))
    {
        return "Brand is required.";
    }

    if (request.Quantity < 0)
    {
        return "Quantity cannot be negative.";
    }

    if (request.Price < 0)
    {
        return "Price cannot be negative.";
    }

    return null;
}
