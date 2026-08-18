using System.Text.Json;
using ABCPharmacy.Api.Models;

namespace ABCPharmacy.Api.Services;

public sealed class PharmacyStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _dataFilePath;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public PharmacyStore(IWebHostEnvironment environment)
    {
        var dataDirectory = Path.Combine(environment.ContentRootPath, "Data");
        Directory.CreateDirectory(dataDirectory);
        _dataFilePath = Path.Combine(dataDirectory, "pharmacy.json");
    }

    public async Task<IReadOnlyList<Medicine>> GetMedicinesAsync(string? search)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var medicines = data.Medicines
                .OrderBy(medicine => medicine.FullName)
                .AsEnumerable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                medicines = medicines.Where(medicine =>
                    medicine.FullName.Contains(search, StringComparison.OrdinalIgnoreCase));
            }

            return medicines.ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<IReadOnlyList<SaleRecord>> GetSalesAsync()
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            return data.Sales.OrderByDescending(sale => sale.SoldAt).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Medicine> AddMedicineAsync(MedicineRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var medicine = new Medicine
            {
                Id = data.NextMedicineId++,
                FullName = request.FullName.Trim(),
                Notes = request.Notes.Trim(),
                ExpiryDate = request.ExpiryDate,
                Quantity = request.Quantity,
                Price = Math.Round(request.Price, 2),
                Brand = request.Brand.Trim()
            };

            data.Medicines.Add(medicine);
            await WriteDataAsync(data);
            return medicine;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<SaleResult> RecordSaleAsync(SaleRequest request)
    {
        await _lock.WaitAsync();
        try
        {
            var data = await ReadDataAsync();
            var medicine = data.Medicines.FirstOrDefault(item => item.Id == request.MedicineId);
            if (medicine is null)
            {
                return SaleResult.Failed("Medicine was not found.");
            }

            if (medicine.Quantity < request.Quantity)
            {
                return SaleResult.Failed("Sale quantity is greater than available stock.");
            }

            medicine.Quantity -= request.Quantity;

            var sale = new SaleRecord
            {
                Id = data.NextSaleId++,
                MedicineId = medicine.Id,
                MedicineName = medicine.FullName,
                Quantity = request.Quantity,
                UnitPrice = medicine.Price,
                TotalPrice = Math.Round(medicine.Price * request.Quantity, 2),
                SoldAt = DateTime.UtcNow
            };

            data.Sales.Add(sale);
            await WriteDataAsync(data);
            return SaleResult.Succeeded(sale);
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task<PharmacyData> ReadDataAsync()
    {
        if (!File.Exists(_dataFilePath))
        {
            var seedData = PharmacyData.CreateSeed();
            await WriteDataAsync(seedData);
            return seedData;
        }

        await using var stream = File.OpenRead(_dataFilePath);
        return await JsonSerializer.DeserializeAsync<PharmacyData>(stream, JsonOptions)
            ?? new PharmacyData();
    }

    private async Task WriteDataAsync(PharmacyData data)
    {
        await using var stream = File.Create(_dataFilePath);
        await JsonSerializer.SerializeAsync(stream, data, JsonOptions);
    }

    private sealed class PharmacyData
    {
        public int NextMedicineId { get; set; } = 1;
        public int NextSaleId { get; set; } = 1;
        public List<Medicine> Medicines { get; set; } = [];
        public List<SaleRecord> Sales { get; set; } = [];

        public static PharmacyData CreateSeed()
        {
            return new PharmacyData
            {
                NextMedicineId = 4,
                Medicines =
                [
                    new Medicine
                    {
                        Id = 1,
                        FullName = "Paracetamol 500mg",
                        Notes = "Pain relief and fever reducer.",
                        ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(20)),
                        Quantity = 40,
                        Price = 25.50m,
                        Brand = "ABC Care"
                    },
                    new Medicine
                    {
                        Id = 2,
                        FullName = "Cetirizine 10mg",
                        Notes = "Antihistamine tablet.",
                        ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(8)),
                        Quantity = 8,
                        Price = 14.75m,
                        Brand = "AllerFree"
                    },
                    new Medicine
                    {
                        Id = 3,
                        FullName = "Amoxicillin 250mg",
                        Notes = "Antibiotic capsule.",
                        ExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(5)),
                        Quantity = 25,
                        Price = 62.00m,
                        Brand = "MediPlus"
                    }
                ]
            };
        }
    }
}

public sealed class SaleResult
{
    private SaleResult(bool success, SaleRecord? sale, string? errorMessage)
    {
        Success = success;
        Sale = sale;
        ErrorMessage = errorMessage;
    }

    public bool Success { get; }
    public SaleRecord? Sale { get; }
    public string? ErrorMessage { get; }

    public static SaleResult Succeeded(SaleRecord sale)
    {
        return new SaleResult(true, sale, null);
    }

    public static SaleResult Failed(string errorMessage)
    {
        return new SaleResult(false, null, errorMessage);
    }
}
