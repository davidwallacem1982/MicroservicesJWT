namespace AuthService.Domain.Exceptions;

public class DomainException : Exception
{
    public string Code { get; }

    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }
}

public class UserNotFoundException : DomainException
{
    public UserNotFoundException(Guid id)
        : base("USER_NOT_FOUND", $"Usuário com Id '{id}' não encontrado.") { }

    public UserNotFoundException(string email)
        : base("USER_NOT_FOUND", $"Usuário com e-mail '{email}' não encontrado.") { }
}

public class UserAlreadyExistsException : DomainException
{
    public UserAlreadyExistsException(string email)
        : base("USER_ALREADY_EXISTS", $"Usuário com e-mail '{email}' já existe.") { }
}

public class InvalidCredentialsException : DomainException
{
    public InvalidCredentialsException()
        : base("INVALID_CREDENTIALS", "E-mail ou senha inválidos.") { }
}

public class InvalidTokenException : DomainException
{
    public InvalidTokenException(string reason = "Token inválido ou expirado.")
        : base("INVALID_TOKEN", reason) { }
}

public class TokenRevokedException : DomainException
{
    public TokenRevokedException()
        : base("TOKEN_REVOKED", "Token foi revogado. Faça login novamente.") { }
}

public class UserInactiveException : DomainException
{
    public UserInactiveException()
        : base("USER_INACTIVE", "Conta de usuário está desativada.") { }
}
