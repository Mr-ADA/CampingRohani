using CampingRohani.Data;
using CampingRohani.Helper;
using CampingRohani.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace CampingRohani.Services
{
    /// <summary>
    /// Counter increments run inside a transaction with a pessimistic row lock
    /// (SELECT ... FOR UPDATE), so concurrent requests are serialized by the database —
    /// the same guarantee an in-process queue would give, but valid across processes.
    ///
    /// If the caller already has an open transaction, the service joins it; otherwise it
    /// opens (and commits) its own short transaction.
    /// </summary>
    public class CounterService : ICounterService
    {
        private readonly CampingRohaniContext _db;

        public CounterService(CampingRohaniContext db)
        {
            _db = db;
        }

        public async Task<(string RegistrationId, int RunningNumber)> NextRegistrationAsync(int campId, string campCode)
        {
            var ownsTransaction = _db.Database.CurrentTransaction is null;
            IDbContextTransaction? tx = ownsTransaction ? await _db.Database.BeginTransactionAsync() : null;
            try
            {
                var rows = await _db.RegistrationCounters
                    .FromSqlRaw("SELECT * FROM RegistrationCounters WHERE CampId = {0} FOR UPDATE", campId)
                    .ToListAsync();

                var counter = rows.SingleOrDefault();
                if (counter is null)
                {
                    counter = new RegistrationCounter { CampId = campId, LastRunningNumber = 0 };
                    _db.RegistrationCounters.Add(counter);
                }

                counter.LastRunningNumber++;
                var registrationId = RegistrationCode.Create(campCode, counter.LastRunningNumber);
                await _db.SaveChangesAsync();

                if (ownsTransaction) await tx!.CommitAsync();
                return (registrationId, counter.LastRunningNumber);
            }
            catch
            {
                if (ownsTransaction && tx is not null) await tx.RollbackAsync();
                throw;
            }
            finally
            {
                if (tx is not null) await tx.DisposeAsync();
            }
        }

        public async Task<(string PaymentId, int RunningNumber)> NextPaymentAsync(int campId)
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var ownsTransaction = _db.Database.CurrentTransaction is null;
            IDbContextTransaction? tx = ownsTransaction ? await _db.Database.BeginTransactionAsync() : null;
            try
            {
                var rows = await _db.PaymentCounters
                    .FromSqlRaw("SELECT * FROM PaymentCounters WHERE CampId = {0} AND CounterDate = {1} FOR UPDATE", campId, today)
                    .ToListAsync();

                var counter = rows.SingleOrDefault();
                if (counter is null)
                {
                    counter = new PaymentCounter { CampId = campId, CounterDate = today, LastRunningNumber = 0 };
                    _db.PaymentCounters.Add(counter);
                }

                counter.LastRunningNumber++;
                await _db.SaveChangesAsync();

                if (ownsTransaction) await tx!.CommitAsync();

                var paymentId = $"{campId:D2}{today:ddMMyyyy}{counter.LastRunningNumber:D4}";
                return (paymentId, counter.LastRunningNumber);
            }
            catch
            {
                if (ownsTransaction && tx is not null) await tx.RollbackAsync();
                throw;
            }
            finally
            {
                if (tx is not null) await tx.DisposeAsync();
            }
        }

        public async Task<(string ParticipantId, int RunningNumber)> NextParticipantAsync(int year)
        {
            var ownsTransaction = _db.Database.CurrentTransaction is null;
            IDbContextTransaction? tx = ownsTransaction ? await _db.Database.BeginTransactionAsync() : null;
            try
            {
                var rows = await _db.ParticipantCounters
                    .FromSqlRaw("SELECT * FROM ParticipantCounters WHERE `Year` = {0} FOR UPDATE", year)
                    .ToListAsync();

                var counter = rows.SingleOrDefault();
                if (counter is null)
                {
                    counter = new ParticipantCounter { Year = year, LastRunningNumber = 0 };
                    _db.ParticipantCounters.Add(counter);
                }

                counter.LastRunningNumber++;
                await _db.SaveChangesAsync();

                if (ownsTransaction) await tx!.CommitAsync();

                return ($"P{year}{counter.LastRunningNumber:D4}", counter.LastRunningNumber);
            }
            catch
            {
                if (ownsTransaction && tx is not null) await tx.RollbackAsync();
                throw;
            }
            finally
            {
                if (tx is not null) await tx.DisposeAsync();
            }
        }
    }
}
