namespace ModernCVProject.Application.Common;

/// <summary>Kullanıcıya gösterilebilecek, beklenen hatalar. Diğer bütün hatalar genel bir iletiyle döner.</summary>
public abstract class AppException(string message) : Exception(message);

public sealed class NotFoundException(string message = "Kayıt bulunamadı. Silinmiş olabilir.") : AppException(message);

public sealed class ForbiddenException(string message = "Bu işlem için yetkiniz yok.") : AppException(message);

/// <summary>Asistan şu anda yanıt veremiyor.</summary>
public sealed class AssistantUnavailableException(string message, bool limitReached = false) : AppException(message)
{
    /// <summary>true: günlük veya aylık kullanım sınırı doldu.</summary>
    public bool LimitReached => limitReached;
}

public sealed class OperationFailedException(string message) : AppException(message);

public sealed class ValidationFailedException(IReadOnlyDictionary<string, string[]> errors)
    : AppException("Bazı alanlar geçerli değil.")
{
    public ValidationFailedException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] }) { }

    /// <summary>Alan adı ve hataları.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
