namespace UserService.Domain.Exceptions;

public class DomainException : Exception
{
    public string Code { get; }
    public DomainException(string code, string message) : base(message) { Code = code; }
}

public class UserNotFoundException : DomainException
{
    public UserNotFoundException(Guid id) : base("USER_NOT_FOUND", $"Usuário '{id}' não encontrado.") { }
}

public class UserAlreadyExistsException : DomainException
{
    public UserAlreadyExistsException(string email) : base("USER_ALREADY_EXISTS", $"Usuário com e-mail '{email}' já existe.") { }
}

public class UserInactiveException : DomainException
{
    public UserInactiveException() : base("USER_INACTIVE", "Conta de usuário está desativada.") { }
}
