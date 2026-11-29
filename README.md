# API_DDD — Template de API com Domain-Driven Design

Template de uma API em **ASP.NET Core** seguindo os padrões do **DDD (Domain-Driven Design)**.

O projeto tem dois objetivos:

1. **Estudo**: servir como exemplo prático e comentado de DDD (Aggregates, Value Objects, Domain Events, Repositories, etc.).
2. **Reuso**: ser um ponto de partida limpo para novos projetos. Basta clonar, renomear o namespace e adaptar o domínio.

> Referência teórica: *"Best Practice - An Introduction to Domain-Driven Design"*, MSDN Magazine (fevereiro de 2009).

---

## Sumário

- [Visão geral da arquitetura](#visão-geral-da-arquitetura)
- [Estrutura de pastas](#estrutura-de-pastas)
- [Conceitos de DDD usados](#conceitos-de-ddd-usados)
- [Funcionalidades](#funcionalidades)
- [Tratamento de erros](#tratamento-de-erros)
- [Tecnologias](#tecnologias)
- [Como executar](#como-executar)
- [Como adaptar para um novo projeto](#como-adaptar-para-um-novo-projeto)
- [Decisões de projeto](#decisões-de-projeto)
- [Roadmap](#roadmap)
- [Convenções](#convenções)

---

## Visão geral da arquitetura

O projeto é dividido em camadas. A regra principal é a **direção das dependências**: as camadas externas conhecem as internas, nunca o contrário.

```
API  ──►  Application  ──►  Domain  ◄──  Infrastructure
```

| Camada | Responsabilidade |
|---|---|
| **Domain** | Regras de negócio puras: Aggregates, Entities, Value Objects, Domain Events, interfaces de repositório e de serviços de domínio. Não depende de nenhuma outra camada nem de framework. |
| **Application** | Orquestra os casos de uso (handlers, commands, DTOs). Não contém regra de negócio, apenas coordena o domínio. |
| **Infrastructure** | Detalhes técnicos: EF Core, SQL Server, hash de senha, cookies, validação do token do Google. Implementa as interfaces definidas no Domain/Application. |
| **API** | Porta de entrada HTTP: controllers, middlewares e configuração (`Program.cs`). |

**Por que isso importa?** Com o domínio isolado, é possível trocar o banco, o provedor de login ou o framework web sem mexer nas regras de negócio, e testar o domínio sem subir infraestrutura.

---

## Estrutura de pastas

Namespace raiz: `API_DDD`

```
API_DDD/
├── Domain/
│   ├── Aggregates/
│   │   ├── Users/
│   │   │   ├── User.cs                    # Aggregate Root
│   │   │   └── IUserRepository.cs
│   │   └── Events/
│   │       ├── UserCreatedEvent.cs
│   │       ├── UserActivatedEvent.cs
│   │       └── UserDeactivatedEvent.cs
│   ├── ValueObjects/
│   │   ├── Email.cs
│   │   ├── Password.cs
│   │   ├── ExternalLogin.cs
│   │   └── ExternalLoginProvider.cs
│   ├── Services/
│   │   └── IPasswordHasher.cs             # Hash(plain) / Verify(plain, hash)
│   ├── SeedWork/
│   │   ├── Entity.cs                      # Id (Guid) + igualdade por tipo e Id
│   │   ├── AggregateRoot.cs               # Entity + Domain Events
│   │   ├── ValueObject.cs                 # Base com igualdade por valor
│   │   ├── IAuditable.cs
│   │   └── ISoftDeletable.cs
│   └── Exceptions/
│       └── AppException.cs                # Base + NotFound, Conflict, Forbidden, Validation
│
├── Application/
│   └── Services/
│       └── Auth/
│           ├── LoginCommand.cs / LoginHandler.cs
│           ├── SignUpCommand.cs / SignUpHandler.cs
│           ├── GoogleLoginCommand.cs / GoogleLoginHandler.cs
│           ├── GoogleIdentity.cs
│           ├── IGoogleTokenValidator.cs
│           └── AuthenticatedUserDto.cs    # record (Id, Name, Email)
│
├── Infrastructure/
│   ├── Persistence/
│   │   ├── AppDbContext.cs                # Também implementa IUnitOfWork
│   │   ├── Configurations/
│   │   │   └── UserConfiguration.cs
│   │   └── Repositories/
│   │       └── UserRepository.cs
│   └── Security/
│       ├── ICookieAuthService.cs / CookieAuthService.cs
│       ├── BCryptPasswordHasher.cs
│       ├── GoogleAuthOptions.cs
│       └── GoogleTokenValidator.cs
│
└── API_DDD/                               # Projeto Web API
    ├── Controllers/
    │   └── AuthController.cs
    ├── Middlewares/
    │   └── ExceptionHandlingMiddleware.cs
    └── Program.cs
```

> Esta árvore reflete o estado atual do template e evolui junto com ele.

---

## Conceitos de DDD usados

### Entity e Aggregate Root
`Entity` gera o `Id` (`Guid`) na criação e compara objetos por **tipo + Id**.
`AggregateRoot` estende `Entity` e guarda uma lista de **Domain Events** (`AddDomainEvent`, `ClearDomainEvents`).
`User` é o Aggregate Root: tudo que altera o usuário passa por ele, e é ele quem garante as regras (ex.: `EnsureCanLogin()`, `ConfirmEmail()`, `ChangePassword`).

### Value Objects
Objetos imutáveis, sem identidade, comparados por valor. Eles validam a si mesmos na criação, então **um valor inválido nunca existe no domínio**.

- `Email`: valida e normaliza o e-mail.
- `Password`: guarda apenas o hash. `Create(plain, hasher)` valida a regra (mínimo de 8 caracteres, uma letra maiúscula e um número); `FromHash` reconstrói a partir do banco; `Matches` compara.
- `ExternalLogin` / `ExternalLoginProvider`: vínculo do usuário com um provedor externo (ex.: Google).

### Domain Events
Fatos relevantes que aconteceram no domínio: `UserCreatedEvent`, `UserActivatedEvent`, `UserDeactivatedEvent`. O Aggregate os registra e a infraestrutura decide o que fazer com eles.

### Repository
`IUserRepository` fica no Domain (é o contrato). A implementação (`UserRepository`) fica na Infrastructure. Métodos: `GetByEmailAsync`, `GetByIdAsync`, `GetByExternalLoginAsync`, `ExistsByEmailAsync`, `AddAsync`.

### Unit of Work
`AppDbContext` implementa `IUnitOfWork`. Os handlers salvam tudo de uma vez ao final do caso de uso.

### Domain Service
`IPasswordHasher` é uma abstração do domínio. O hash real (BCrypt) é detalhe de infraestrutura, injetado de fora.

### Application Services (Handlers)
Cada caso de uso é um handler com `HandleAsync(command, cancellationToken)`. O handler busca o Aggregate, chama o comportamento do domínio e persiste, **sem conter regra de negócio**.

---

## Funcionalidades

### Autenticação

| Funcionalidade | Descrição |
|---|---|
| **Login** | E-mail + senha. Credenciais inválidas sempre retornam a mesma mensagem (`ForbiddenException`), para não revelar se o e-mail existe. |
| **Logout** | Encerra a sessão por cookie. |
| **SignUp** | Cadastro com `Name`, `Email`, `Password` e `Surname` (opcional). O usuário já sai logado após o cadastro. |
| **Login/SignUp com Google** | Fluxo por **ID Token**: o cliente envia o `idToken`, a API valida. Um único endpoint (`POST api/auth/google`) faz login e cadastro. |

A sessão usa **cookie authentication** persistente, com claims `NameIdentifier`, `Name` e `Email`.

---

## Tratamento de erros

O domínio lança exceções tipadas que herdam de `AppException`. O `ExceptionHandlingMiddleware` converte cada uma na resposta HTTP correta, então **os controllers não têm `try/catch`**.

| Exceção | HTTP |
|---|---|
| `ValidationException` | 400 |
| `ForbiddenException` | 403 |
| `NotFoundException` | 404 |
| `ConflictException` | 409 |

**Cadastro concorrente com o mesmo e-mail:** se duas requisições passam na checagem ao mesmo tempo, o índice único do banco barra a segunda. O `AppDbContext` traduz a violação do SQL Server (erros 2601/2627) em `ConflictException` (409) em vez de deixar virar um erro 500.

---

## Tecnologias

- ASP.NET Core (Web API, controllers, OpenAPI)
- Entity Framework Core
- SQL Server
- BCrypt (hash de senha)
- Cookie Authentication
- Google.Apis.Auth (validação do ID Token do Google)

---

## Como executar

### Pré-requisitos
- SDK do .NET
- SQL Server (local ou em container)
- (Opcional) Credenciais do Google para o login social

### Configuração

Em `appsettings.json` (ou *user secrets*):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "<sua-connection-string>"
  },
  "Authentication": {
    "Google": {
      "ClientId": "<seu-google-client-id>"
    }
  }
}
```

### Rodando

```bash
dotnet restore
dotnet ef database update
dotnet run --project API_DDD
```

---

## Como adaptar para um novo projeto

1. Clone o repositório e **renomeie o namespace** `API_DDD`.
2. Mantenha `SeedWork`, `Exceptions` e o middleware: são a base reutilizável.
3. Substitua/adicione seus Aggregates em `Domain/Aggregates/<NomeDoAggregate>/`.
4. Crie os Value Objects do seu domínio em `Domain/ValueObjects/`, seguindo o exemplo de `Email`.
5. Para cada Aggregate, crie a interface `I<Nome>Repository` no Domain e a implementação em `Infrastructure/Persistence/Repositories/`.
6. Crie a `IEntityTypeConfiguration` correspondente em `Infrastructure/Persistence/Configurations/`.
7. Crie commands e handlers em `Application/Services/<Feature>/`.
8. Exponha tudo em controllers finos e registre as dependências no `Program.cs`.

---

## Decisões de projeto

- **Logins externos em tabela separada** (`UserExternalLogins`): é uma coleção própria do Aggregate `User`, com uma linha por provedor e índice único em `Provider + ProviderUserId`. Assim novos provedores entram sem alterar a tabela de usuários.
- **`Password` opcional no `User`:** quem entra só pelo Google não tem senha.
- **Vínculo automático por e-mail:** se já existe conta com o mesmo e-mail, o login do Google é vinculado a ela. Se a conta ainda não tinha o e-mail confirmado, a senha é removida (evita que alguém que cadastrou o e-mail de terceiros mantenha acesso). Contas confirmadas mantêm a senha.
- **E-mail confirmado no login Google:** o Google já verificou o e-mail.
- **Sem nome vindo do Google:** usa-se o prefixo do e-mail como fallback.
- **Mensagem única para credenciais inválidas:** evita enumeração de usuários.
- **Índice único em `Email`:** a unicidade é garantida pelo banco, não só pela checagem em código.
- **Sem frontend neste projeto:** o foco é apenas a API, fácil de adaptar.

---

## Roadmap

- [ ] Endpoint de SignUp no `AuthController`
- [ ] Confirmação de e-mail por link/token
- [ ] Foto de perfil (depende de um sistema de storage)
- [ ] Campos adicionais de perfil (ex.: telefone, data de nascimento)
- [ ] Testes unitários do domínio
- [ ] Dispatch dos Domain Events

---

## Convenções

- **Identificadores em inglês** (classes, métodos, variáveis, propriedades).
- **Clean Code** sempre que possível: nomes claros, métodos pequenos, uma responsabilidade por classe.
- **Domínio rico:** regras no domínio, nunca nos controllers ou handlers.
- **Imutabilidade** em Value Objects e DTOs (`record`).
