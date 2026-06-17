using System.Security.Cryptography;
using Serilog;

namespace CloudUnderstanding.Services;

public class CandidateService
{
    private const string AuditFile = "candidate_audit.csv";

    private const string CandidatePrefix = "CAN";

    private const string ValidCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public string GetOrCreateCandidateId(string emailAddress)
    {
        var existing = FindByEmail(emailAddress);

        if(existing != null)
        {
            Log.Information("Existing Candidate ID {ID} reused for {email}", existing.CandidateId, emailAddress);
            return existing.CandidateId;
        }

        string candidateId = GenerateCandidateId();
        // while (LoadRecords().Any(r => r.CandidateId == candidateId))
        // {
        //     candidateId = GenerateCandidateId();
        // }

        SaveRecord(new CandidateRecord
        {
            CandidateId = candidateId,
            EmailAddress = emailAddress,
            IssuedUtc = DateTime.UtcNow
        });

        Log.Information("Candidate ID {ID} assigned to {email}", candidateId, emailAddress);


        return candidateId;
    }

    public string GenerateCandidateId()
    {
        Span<char> suffix = stackalloc char[4];

        for (int i = 0; i < suffix.Length; i++)
        {
            suffix[i] =
                ValidCharacters[
                    RandomNumberGenerator.GetInt32(
                        ValidCharacters.Length)];
        }

        string date =
            DateTime.UtcNow.ToString("yyyyMMdd");

        return $"{CandidatePrefix}-{date}-{new string(suffix)}";
    }

    private List<CandidateRecord> LoadRecords()
    {
        var records = new List<CandidateRecord>();

        if (!File.Exists(AuditFile))
        {
            return records;
        }

        var lines = File.ReadAllLines(AuditFile);

        foreach (var line in lines.Skip(1))
        {
            var parts = line.Split(',');

            if (parts.Length != 3)
            {
                continue;
            }

            records.Add(new CandidateRecord
            {
                CandidateId = parts[0],
                EmailAddress = parts[1],
                IssuedUtc = DateTime.Parse(parts[2])
            });
        }

        return records;
    }

    private CandidateRecord? FindByEmail(string emailAddress)
    {
        return LoadRecords()
            .FirstOrDefault(r =>
                r.EmailAddress.Equals(
                    emailAddress,
                    StringComparison.OrdinalIgnoreCase));
    }

    private void SaveRecord(
    CandidateRecord record)
    {
        bool fileExists = File.Exists(AuditFile);

        using var writer = new StreamWriter(AuditFile, append: true);

        if (!fileExists)
        {
            writer.WriteLine("CandidateId,EmailAddress,IssuedUtc");
        }

        writer.WriteLine(
            $"{record.CandidateId}," +
            $"{record.EmailAddress}," +
            $"{record.IssuedUtc:o}");
    }
}

public class CandidateRecord
{
    public string CandidateId { get; set; } = string.Empty;

    public string EmailAddress { get; set; } = string.Empty;

    public DateTime IssuedUtc { get; set; }
}