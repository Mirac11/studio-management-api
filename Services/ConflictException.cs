namespace StudioManagement.Services;

// İstek biçimce doğru ama mevcut kayıtlarla çelişiyorsa (ör. salona bağlı oturum varken salonu silmek)
// servis bu hatayı fırlatır; ApiExceptionFilter bunu 409 Conflict yanıtına çevirir.
public class ConflictException(string message) : Exception(message);
