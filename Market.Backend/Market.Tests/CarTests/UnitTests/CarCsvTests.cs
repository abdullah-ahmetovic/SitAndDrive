using System.Text;
using FluentValidation;
using Market.Application.Common.Exceptions;
using Market.Application.Modules.SitDrive.Cars.Commands.CreateCar;
using Market.Application.Modules.SitDrive.Cars.Commands.ImportCars;
using Market.Application.Modules.SitDrive.Cars.Csv;
using Market.Application.Modules.SitDrive.Cars.Queries.ExportCars;
using Market.Domain.SitDrive.Entities;
using Market.Domain.SitDrive.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Market.Tests.CarTests.UnitTests;

public class CarCsvTests
{
    private const int FirmId = 1001;

    /// <summary>
    /// Sends CreateCarCommand like MediatR does in the app: first the validator, then the handler.
    /// </summary>
    private sealed class CreateCarSender(DatabaseContext db) : ISender
    {
        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
        {
            var command = (CreateCarCommand)(object)request;
            await new CreateCarCommandValidator(new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero)))
                .ValidateAndThrowAsync(command, ct);
            object id = await new CreateCarCommandHandler(db).Handle(command, ct);
            return (TResponse)id;
        }

        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    /// <summary>Fails the save of a car with the given plate, like an unexpected database error.</summary>
    private sealed class FailForPlate(string plate) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
        {
            if (eventData.Context!.ChangeTracker.Entries<Car>().Any(x => x.State == EntityState.Added && x.Entity.LicensePlate == plate))
                throw new DbUpdateException("Timeout on table Cars");
            return base.SavingChangesAsync(eventData, result, ct);
        }
    }

    private static DatabaseContext GetInMemoryDbContext(SaveChangesInterceptor? interceptor = null)
    {
        var builder = new DbContextOptionsBuilder<DatabaseContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()); // Each test gets a new database
        if (interceptor is not null)
            builder.AddInterceptors(interceptor);
        var options = builder.Options;

        var context = new DatabaseContext(options, new FakeTimeProvider());
        context.Branches.Add(new Branch { Id = 1, FirmId = FirmId, Name = "Sarajevo - Centar", Address = "A", Email = "b@test.ba", PhoneNumber = "1" });
        context.Manufacturers.Add(new Manufacturer { Id = 1, FirmId = FirmId, Name = "Volkswagen" });
        context.CarModels.Add(new CarModel { Id = 1, FirmId = FirmId, ManufacturerId = 1, Name = "Golf 7" });
        context.Cars.Add(new Car
        {
            Id = 1, FirmId = FirmId, BranchId = 1, ManufacturerId = 1, CarModelId = 1, LicensePlate = "SA-123", Vin = "VIN-1",
            Color = "Crna", Year = 2018, PowerKw = 81, FuelConsumption = 5.4, DailyPrice = 85.5m,
            Transmission = CarTransmission.Manual, Status = EntityStatus.Active
        });
        context.SaveChanges();

        return context;
    }

    private static Task<ImportCarsResultDto> Import(DatabaseContext context, string csv) =>
        new ImportCarsCommandHandler(context, new CreateCarSender(context), NullLogger<ImportCarsCommandHandler>.Instance)
            .Handle(new ImportCarsCommand(new MemoryStream(Encoding.UTF8.GetBytes(csv)), csv.Length), CancellationToken.None);

    private static string Header => string.Join(';', CarCsv.Header);

    [Fact]
    public async Task Export_UsesSemicolonsAndTheDecimalComma()
    {
        using var context = GetInMemoryDbContext();

        var bytes = await new ExportCarsQueryHandler(context).Handle(new ExportCarsQuery(), CancellationToken.None);
        var lines = Encoding.UTF8.GetString(bytes).TrimStart('﻿').Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(Header, lines[0]);
        Assert.Equal("SA-123;VIN-1;Volkswagen;Golf 7;Sarajevo - Centar;Crna;2018;Manuelni;81;5,4;85,50;Aktivan", lines[1]);
    }

    [Fact]
    public async Task Import_GoodRowsAreAddedAndBadRowsReported()
    {
        using var context = GetInMemoryDbContext();
        var csv = string.Join("\n",
            Header,
            "SA-500;VIN-500;volkswagen;golf 7;Sarajevo - Centar;Bijela;2022;Automatik;110;6,2;99,90;Aktivan",
            "SA-123;VIN-501;Volkswagen;Golf 7;Sarajevo - Centar;Plava;2020;Manuelni;81;5;80;Aktivan",  // plate exists
            "SA-502;VIN-502;Tesla;Model 3;Sarajevo - Centar;Bijela;2023;Automatik;200;0;150;Aktivan",  // unknown make
            "SA-503;VIN-503;Volkswagen;Golf 7;Sarajevo - Centar;Siva;2021;Manuelni;0;5;80;Aktivan",    // power 0
            "SA-504;VIN-504;Volkswagen;Golf 7;Sarajevo - Centar;Siva;2021;Manuelni;81;5;80.50;Aktivan"); // dot, not comma

        var result = await Import(context, csv);

        Assert.Equal(1, result.Imported);
        Assert.Equal([3, 4, 5, 6], result.Errors.Select(x => x.Row));
        Assert.Contains("već postoji", result.Errors[0].Message);
        Assert.Contains("Tesla", result.Errors[1].Message);
        Assert.Contains("Snaga mora biti veća od 0", result.Errors[2].Message);
        Assert.Contains("decimalnim zarezom", result.Errors[3].Message);

        var car = await context.Cars.SingleAsync(x => x.LicensePlate == "SA-500");
        Assert.Equal(99.90m, car.DailyPrice);
        Assert.Equal(CarTransmission.Automatic, car.Transmission);
        Assert.Equal(FirmId, car.FirmId);
    }

    [Fact]
    public async Task ExportedFile_CanBeImportedAgainAfterChangingThePlates()
    {
        using var context = GetInMemoryDbContext();
        var exported = Encoding.UTF8.GetString(
            await new ExportCarsQueryHandler(context).Handle(new ExportCarsQuery(), CancellationToken.None));

        var result = await Import(context, exported.Replace("SA-123", "SA-124").Replace("VIN-1", "VIN-2"));

        Assert.Equal(1, result.Imported);
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData("Tablica;VIN\nSA-1;V1")] // wrong header
    [InlineData("")]                      // no header
    public async Task Import_WrongHeader_IsRejected(string csv)
    {
        using var context = GetInMemoryDbContext();

        await Assert.ThrowsAsync<MarketBusinessRuleException>(() => Import(context, csv));
    }

    [Fact]
    public async Task Import_DatabaseErrorOnOneRow_ReportsItAndSavesTheOthers()
    {
        using var context = GetInMemoryDbContext(new FailForPlate("SA-302"));
        var csv = string.Join("\n",
            Header,
            "SA-301;VIN-301;Volkswagen;Golf 7;Sarajevo - Centar;Bijela;2020;Manuelni;81;5,4;80,00;Aktivan",
            "SA-302;VIN-302;Volkswagen;Golf 7;Sarajevo - Centar;Bijela;2020;Manuelni;81;5,4;80,00;Aktivan",
            "SA-303;VIN-303;Volkswagen;Golf 7;Sarajevo - Centar;Bijela;2020;Manuelni;81;5,4;80,00;Aktivan");

        var result = await Import(context, csv);

        Assert.Equal(2, result.Imported);
        var error = Assert.Single(result.Errors);
        Assert.Equal(3, error.Row); // the file row: header is row 1
        Assert.Equal(ImportCarsCommandHandler.DatabaseErrorMessage, error.Message);
        Assert.Equal(["SA-123", "SA-301", "SA-303"], context.Cars.AsNoTracking().OrderBy(x => x.LicensePlate).Select(x => x.LicensePlate).ToArray());
    }

    [Fact]
    public void ParseLine_HandlesQuotedFields()
    {
        var fields = CarCsv.ParseLine("SA-1;\"Crna; metalik\";\"Rekao \"\"da\"\"\"");

        Assert.Equal(["SA-1", "Crna; metalik", "Rekao \"da\""], fields);
    }
}
