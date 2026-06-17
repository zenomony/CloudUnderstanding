using System.Security.Cryptography;

namespace CloudUnderstanding.Services;

public class CandidateService
{
    private const string CandidatePrefix = "CAN";

    private const string ValidCharacters =
        "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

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
}