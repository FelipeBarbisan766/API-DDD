# API_DDD — Template de API com Domain-Driven Design

Template de uma API em **ASP.NET Core (.NET 10)** seguindo os padrões do **DDD (Domain-Driven Design)**.

O projeto tem dois objetivos:

1. **Estudo**: servir como exemplo prático de DDD (Aggregates, Value Objects, Domain Events, Repositories, etc.).
2. **Reuso**: ser um ponto de partida limpo para novos projetos.

> Referência teórica: *"Best Practice - An Introduction to Domain-Driven Design"*, MSDN Magazine (fevereiro de 2009).

---

## Sumário

- [Visão geral da arquitetura](#visão-geral-da-arquitetura)
- [Estrutura de pastas](#estrutura-de-pastas)
- [Conceitos de DDD usados](#conceitos-de-ddd-usados)
- [Funcionalidades](#funcionalidades)
- [Dados pessoais e LGPD](#dados-pessoais-e-lgpd)
- [Tratamento de erros](#tratamento-de-erros)
- [Tecnologias](#tecnologias)
- [Como executar](#como-executar)
- [Testes](#testes)
- [Como adaptar para um novo projeto](#como-adaptar-para-um-novo-projeto)
- [Decisões de projeto](#decisões-de-projeto)
- [Roadmap](#roadmap)
- [Convenções](#convenções)

---

## Visão geral da arquitetura

A regra principal é a **direção das dependências**: as camadas externas conhecem as internas, nunca o contrário.

```
API  ──►  Application  ──►  Domain  ◄──  Infrastructure
```

| Camada | Responsabilidade |
|---|---|
| **Domain** | Regras de negócio puras: Aggregates, Value Objects, Domain Events e contratos. Não depende de outras camadas. |
| **Application** | Orquestra os casos de uso (commands, queries, handlers, DTOs) e define os contratos dos serviços externos que usa. |
| **Infrastructure** | Detalhes técnicos: EF Core, SQL Server, criptografia, e-mail, imagens, cookies e Google. Implementa os contratos. |
| **API** | Porta de entrada HTTP: controllers, middlewares e *composition root* (`Program.cs`). |

A API referencia a Infrastructure apenas para registrar as dependências. A Application **nunca** referencia a Infrastructure: por isso interfaces como `ICookieAuthService` e `IGoogleTokenValidator` ficam na Application.

---

## Estrutura de pastas

```
API-DDD/
├── src/
│   ├── API-DDD.Domain/
│   │   ├── Aggregates/
│   │   │   ├── Users/            # User (Aggregate Root), IUserRepository
│   │   │   └── Events/           # UserCreated, UserActivated, UserDeactivated,
│   │   │                         # VerificationCodeIssued
│   │   ├── ValueObjects/         # Email, Password, ExternalLogin, ExternalLoginProvider,
│   │   │                         # VerificationCode, ProfileImage, Cpf, ProtectedCpf,
│   │   │                         # PhoneNumber, BirthDate
│   │   ├── Services/             # IPasswordHasher, IVerificationCodeGenerator, ICpfProtector
│   │   ├── SeedWork/             # Entity, AggregateRoot, ValueObject, IAuditable,
│   │   │                         # ISoftDeletable, IDomainEventHandler<T>,
│   │   │                         # IDomainEventDispatcher
│   │   └── Exceptions/           # AppException e derivadas
│   │
│   ├── API-DDD.Application/
│   │   ├── DependencyInjection.cs        # AddApplication()
│   │   ├── EventHandlers/                # SendVerificationCodeEmailHandler
│   │   └── Services/
│   │       ├── Auth/                     # Login, SignUp, GoogleLogin, VerifyCode,
│   │       │                             # UserAuthenticator, LoginResult,
│   │       │                             # AuthenticatedUserDto, ICookieAuthService,
│   │       │                             # IGoogleTokenValidator, IGooglePictureDownloader,
│   │       │                             # GoogleIdentity, GoogleProfilePictureImporter
│   │       ├── Users/                    # GetMe, UpdatePersonalData, UserProfileDto
│   │       ├── Images/                   # UploadProfileImage, ProfileImageUpdater,
│   │       │                             # ProfileImageRules, IProfileImageProcessor,
│   │       │                             # IProfileImageStorage, IProfileImageUrlResolver
│   │       └── Notifications/            # IEmailSender, EmailMessage,
│   │                                     # VerificationCodeEmailTemplate
│   │
│   ├── API-DDD.Infrastructure/
│   │   ├── DependencyInjection.cs        # AddInfrastructure()
│   │   ├── Persistence/                  # AppDbContext, Configurations/, Repositories/
│   │   ├── Security/                     # CookieAuthService, BCryptPasswordHasher,
│   │   │                                 # GoogleTokenValidator, GooglePictureDownloader,
│   │   │                                 # GoogleAuthOptions, VerificationCodeGenerator,
│   │   │                                 # AesGcmCpfProtector,
│   │   │                                 # PersonalDataProtectionOptions
│   │   ├── Mailing/                      # EmailOptions, MailKitEmailSender
│   │   ├── Events/                       # DomainEventDispatcher
│   │   └── Images/                       # SkiaProfileImageProcessor, LocalImageStorage,
│   │                                     # LocalImageStorageOptions,
│   │                                     # PublicProfileImageUrlResolver
│   │
│   └── API-DDD.Api/
│       ├── Controllers/          # AuthController, ProfileImageController,
│       │                         # PersonalDataController
│       ├── Extensions/           # AuthenticationExtensions, ClaimsPrincipalExtensions
│       ├── Middlewares/          # ExceptionHandlingMiddleware
│       └── Program.cs
│
└── tests/
    ├── API-DDD.Domain.Tests/
    ├── API-DDD.Application.Tests/
    └── API-DDD.Api.IntegrationTests/
```

---

## Conceitos de DDD usados

| Conceito | Como aparece no projeto |
|---|---|
| **Entity** | Gera o `Id` (`Guid`) na criação e compara por tipo + Id. |
| **Aggregate Root** | `User` é a única porta para alterar seus dados e protege as próprias regras (`EnsureCanLogin`, `ConfirmEmailWithCode`, `UpdatePersonalData`...). |
| **Value Object** | Imutável, comparado por valor e validado na criação: um valor inválido não chega a existir. |
| **Domain Event** | Um fato do domínio. O `AppDbContext` despacha os eventos **depois** do `SaveChanges`, para não reagir a algo que não foi salvo. |
| **Repository** | Contrato no Domain (`IUserRepository`), implementação na Infrastructure. |
| **Unit of Work** | `AppDbContext` implementa `IUnitOfWork`. |
| **Domain Service** | Contratos como `IPasswordHasher` e `ICpfProtector`; o algoritmo é detalhe de infraestrutura. |
| **Application Service** | Um handler por caso de uso, que coordena o domínio sem conter regra de negócio. |

---

## Funcionalidades

### Autenticação

| Funcionalidade | Endpoint | Descrição |
|---|---|---|
| **Login** | `AuthController` | E-mail + senha. Retorna `202` quando a conta ainda precisa de verificação. |
| **Logout** | `AuthController` | Encerra a sessão. |
| **SignUp** | *endpoint pendente* | O caso de uso existe (`SignUpHandler`): nome, e-mail, senha e sobrenome opcional. |
| **Google** | `POST api/auth/google` | Login e cadastro pelo **ID Token**. |
| **Verificar código** | `POST api/auth/verify-code` | Recebe e-mail, senha e código. |
| **Meu perfil** | `GET api/auth/me` | Retorna os dados do usuário do cookie. |

A sessão usa **cookie authentication** persistente. A API responde `401`/`403` em vez de redirecionar.

### Verificação por e-mail

Contas ainda não verificadas precisam informar um código antes de receber o cookie.

- 6 caracteres (letras e números), armazenado apenas como hash.
- Válido por 10 minutos, com no máximo 3 tentativas.
- Intervalo mínimo de 60 segundos para emitir um novo código.
- Enviado via **MailKit (SMTP)**, em HTML simples, disparado por `VerificationCodeIssuedEvent`.

### Foto de perfil

`POST api/users/me/profile-image` (autenticado, `multipart`).

- Aceita JPEG, PNG ou WebP, até 5 MB e 25 milhões de pixels.
- **SkiaSharp** corrige a orientação, recorta ao centro, gera WebP 512x512 e remove metadados.
- Salva localmente em `wwwroot/uploads`. **Os arquivos são públicos** para quem tiver a URL.

No login com Google, a foto da conta é importada apenas se o usuário ainda não tiver uma. Uma falha nessa importação é registrada no log e não impede o login.

### Dados pessoais

`PUT api/users/me/personal-data` (autenticado): telefone, data de nascimento e CPF. Enviar `null` limpa o campo.

---

## Dados pessoais e LGPD

Medidas já previstas no template (elas não garantem, sozinhas, conformidade com a LGPD):

- Os campos são opcionais e ficam fora do cadastro (coleta mínima).
- O CPF é criptografado com **AES-GCM**; um **HMAC-SHA256** separado garante a unicidade sem descriptografar.
- A API devolve o CPF **mascarado**.
- Menores de 18 anos são aceitos e marcados como menores. **O fluxo de consentimento ainda não existe.**

---

## Tratamento de erros

O `ExceptionHandlingMiddleware` converte exceções que herdam de `AppException`, então os controllers não precisam de `try/catch`.

| Exceção | HTTP |
|---|---|
| `ValidationException` | 400 |
| `UnauthorizedException` | 401 |
| `ForbiddenException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |

Violações de índice único do SQL Server (2601/2627), como em cadastros concorrentes, viram `ConflictException` em vez de erro 500.

---

## Tecnologias

- .NET 10 / ASP.NET Core (controllers, OpenAPI)
- Entity Framework Core + SQL Server
- BCrypt
- Cookie Authentication
- Google.Apis.Auth
- MailKit
- SkiaSharp (+ `SkiaSharp.NativeAssets.Linux.NoDependencies`)
- xUnit + NSubstitute

---

## Como executar

### Pré-requisitos

- SDK do .NET 10
- SQL Server (local ou em container)
- Servidor SMTP
- (Opcional) Client ID do Google

### Configuração

Use *user secrets* para valores sensíveis:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "<sua-connection-string>"
  },
  "Authentication": {
    "Google": { "ClientId": "<seu-google-client-id>" }
  },
  "PersonalDataProtection": {
    "EncryptionKey": "<32 bytes em base64>",
    "HashKey": "<outros 32 bytes em base64>"
  }
}
```

Configure também a seção `Email` com os dados do SMTP (veja `EmailOptions`).

Cada chave pode ser gerada com `openssl rand -base64 32`. Guarde-as com cuidado: perder a `EncryptionKey` torna os CPFs salvos ilegíveis.

### Rodando

```bash
dotnet restore
dotnet ef database update --project src/API-DDD.Infrastructure --startup-project src/API-DDD.Api
dotnet run --project src/API-DDD.Api
```

---

## Testes

```bash
dotnet test
```

Escopo atual: handlers de Login e SignUp, além de `User`, `Email` e `Password`. Começamos por `PasswordTests` (`tests/API-DDD.Domain.Tests/ValueObjects`); os demais estão pendentes.

---

## Como adaptar para um novo projeto

1. Clone o repositório e renomeie o namespace `API_DDD` e os projetos.
2. Mantenha `SeedWork`, `Exceptions`, o dispatcher de eventos e o middleware.
3. Crie seus Aggregates e Value Objects no Domain.
4. Para cada Aggregate, crie o contrato do repositório, a implementação e a `IEntityTypeConfiguration`.
5. Crie commands, queries e handlers na Application.
6. Exponha controllers finos e registre as dependências em `AddApplication` / `AddInfrastructure`.

---

## Decisões de projeto

- **Logins externos em tabela própria** (`UserExternalLogins`), com índice único em `Provider + ProviderUserId`.
- **Senha opcional:** quem entra só pelo Google não tem senha.
- **Vínculo automático por e-mail:** se a conta existente não tinha o e-mail confirmado, a senha é removida; contas confirmadas a mantêm.
- **Google confirma o e-mail:** por isso esse login não exige o código.
- **Nome ausente no Google:** usa-se o prefixo do e-mail.
- **Mensagem única para credenciais inválidas:** evita enumeração de usuários.
- **Sessão órfã:** se o usuário do cookie não existe ou está inativo, `GET api/auth/me` responde `401` e limpa o cookie.
- **Download seguro da foto do Google:** apenas HTTPS em `*.googleusercontent.com`, sem redirects, com limite de tamanho e tempo.
- **Injeção de dependência por camada:** mantém o `Program.cs` enxuto.
- **Sem frontend:** o foco é apenas a API.

---

## Roadmap

- [ ] Endpoint de SignUp no `AuthController`
- [ ] Integrar o código de verificação ao SignUp
- [ ] Testes de `Email`, `User`, `LoginHandler` e `SignUpHandler`
- [ ] Testes de integração da API
- [ ] Consentimento para menores de idade

---

## Convenções

- Identificadores em inglês.
- Clean Code sempre que possível.
- Regras de negócio no domínio, nunca nos controllers.
- Value Objects imutáveis e DTOs como `record`.
