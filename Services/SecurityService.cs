using System.Security.Cryptography;
using TabunganCeritanya.ViewModels;

namespace TabunganCeritanya.Services;

public sealed class SecurityService : ViewModelBase
{
    public const int PinLength = 6;

    private const int Iterations = 120_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    private readonly SettingsService _settings;

    public SecurityService(SettingsService settings) => _settings = settings;

    public bool HasPin =>
        !string.IsNullOrEmpty(_settings.Current.PinHash) && !string.IsNullOrEmpty(_settings.Current.PinSalt);

    public bool Verify(string pin)
    {
        if (!HasPin) return false;

        try
        {
            byte[] salt = Convert.FromBase64String(_settings.Current.PinSalt!);
            byte[] expected = Convert.FromBase64String(_settings.Current.PinHash!);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(pin, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public void SetPin(string pin)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

        _settings.Current.PinSalt = Convert.ToBase64String(salt);
        _settings.Current.PinHash = Convert.ToBase64String(hash);
        _settings.Save();

        OnPropertyChanged(nameof(HasPin));
    }

    public void RemovePin()
    {
        _settings.Current.PinSalt = null;
        _settings.Current.PinHash = null;
        _settings.Save();

        OnPropertyChanged(nameof(HasPin));
    }
}
