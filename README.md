<p align="center">
  <img src="docs/imagens/banner.png" alt="Microservices JWT .NET 8 Banner" width="100%">
</p>

# 🛡️ Microservices JWT .NET 8
> **Arquitetura Limpa, Autenticação Robusta e Microsserviços Escaláveis**

![.NET Version](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet)
![Docker](https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white)
![Clean Architecture](https://img.shields.io/badge/Clean-Architecture-23A8C2?style=for-the-badge)
![Security](https://img.shields.io/badge/Security-JWT_&_Refresh_Tokens-FF6B6B?style=for-the-badge)
![Status](https://img.shields.io/badge/Status-Production_Ready-success?style=for-the-badge)

Uma solução completa de microsserviços desenvolvida em **.NET 8** focada na excelência de segurança para APIs *Enterprise-grade*. Implementa **Clean Architecture** (Arquitetura Limpa), separação rígida de responsabilidades e os mais altos padrões de autenticação JWT com proteção avançada contra ataques de reuso.

---

## 🏗️ A Arquitetura (Microservices)
O ecossistema é dividido em serviços altamente coesos e desacoplados, com seus próprios bancos de dados isolados:

- 🔐 **AuthService (Porta 5001):** O motor de identidade. Responsável por Registrar, Logar, Autenticar, Rotacionar e Revogar sessões.
- 👤 **UserService (Porta 5002):** A API de recursos estritos (CRUD com *Soft Delete*). Protegido do mundo exterior por verificação de Assinatura JWT nativa e autorização baseada em funções (*Role-Based Access Control*).

<p align="center">
  <img src="./docs/imagens/fluxograma.png" alt="Fluxograma da Arquitetura" width="100%">
</p>

### 🧩 Decodificando o Fluxograma (Bloco a Bloco)

A arquitetura foi desenhada para garantir **separação de responsabilidades (SoC)** e máxima segurança (*Zero Trust* na ponta):

1. **📱 Frontend Client App:** É a aplicação consumidora (Web, iOS, Android). Ela nunca conhece o banco de dados diretamente, apenas faz requisições HTTPS e armazena os *Tokens*.
2. **🌐 API Gateway / Load Balancer:** Ponto único de entrada para o mundo exterior (padrão *API Gateway*). Ele gerencia o tráfego externo e roteia as requisições para os microsserviços adequados localizados nas sub-redes internamente (`/api/auth` ou `/api/users`).
3. **🔐 AUTH SERVICE (Porta 5001):** O microsserviço Guardião. É estritamente focado em **Identidade**.
   - **Auth Controller:** Endpoints REST abertos (`POST /login` e `POST /refresh`) para interfacear com a malha da rede.
   - **Application Layer & Validations:** A camada central da *Clean Architecture*. Valida estritamente (via `FluentValidation`) os dados de entrada e orquestra a lógica de negócio protegida imune a vazamentos do Controller.
   - **Security Engine:** O motor interno. Ele interage com o **BCrypt** (Fator 12) para assinar ou checar Senhas. É ele quem constrói e emite o milagroso **Access Token JWT** e a chave de longo prazo, o **Refresh Token**, atrelando as Claims (identificadores) cruciais do usuário de forma inviolável.
   - **🗄️ Auth Database:** Banco de dados isolado (SQLite / SQL Server). Ele é exclusivo da camada *Infrastructure* e armazena apenas as credenciais em formato irreversível (Hashes Bcrypt), guarda os Refresh Tokens válidos e hospeda a **Blacklist** (Tabela `RevokedTokens`), derrubando JWTs sequestrados antes de sua validade natural.
4. **👤 USER SERVICE (Porta 5002):** O microsserviço de Recursos Protegidos. Focado exclusivamente em CRUD de perfis e domínios.
   - **Users Controller (JWT Authorize):** Esse bloco exige o crachá! Ele intercepta requisições não no código do controle, mas via Middleware/Atributo. Sem um cabeçalho *Authorization: Bearer Token* válido gerado pelo `AuthService` (sem estar vencido ou na Blacklist), a requisição é ejetada sumariamente (*HTTP 401 Unauthorized*).
   - **Application Layer & RBAC:** Controla **Role-Based Access Control**. Aplica as regras de quem pode acessar o quê. Apenas a Claim `Role = Admin` vinda autenticada no token consegue desencadear a exclusão permanente de uma conta.
   - **🗄️ User Database:** Outro repositório físico isolado. Usado apenas para perfis de usuário, não possui credenciais (*password=hash*), criando uma arquitetura de dados imune a invasões secundárias. Não salvamos nenhuma senha aqui!

```text
MicroservicesJWT.slnx
├── src/
│   ├── AuthService/ (Domain, Application, Infrastructure, API)
│   └── UserService/ (Domain, Application, Infrastructure, API)
└── tests/
    ├── AuthService.Tests/
    └── UserService.Tests/
```

---

## 🔒 Destaques da Segurança (State-of-the-Art)
Muitas aplicações declaram usar JWT, mas falham nas bordas. Este projeto recusa implementações fracas e blinda o ciclo completo de vida de um token:

1. **Assinatura BCrypt de Fator Alto:** Senhas enviadas pelo usuário geram hashes destrutivos (`BCrypt-Next`) imediatamente.
2. **Access Token & Refresh Token:** Acesso de curta duração em memória (15 minutos) e Sessão longa por Refresh Token (7 dias) vinculada ao device e IP no banco de dados.
3. **Continuous Rotation System:** Cada vez que um Refresh Token renova o acesso, o token antigo é automaticamente **destruído e rotacionado**.
4. **Proteção Anti-Replay Attack:** Se a máquina de destino detectar uma requisição com um Refresh Token "velho" ou já destruído, ela declara a sessão sequestrada e **revoga toda a família de tokens desse usuário**.
5. **Autenticação Stateless com Logout (Blacklist):** O Logout extrai o JTI (Cadeia de Indetidade) do JWT e o injeta numa Tabela de Revogação *em-memória*. O JWT falso se torna lixo digital instantaneamente.

---

## ⚙️ Tecnologias e Padrões Aplicados

* **Core:** .NET 8 (Web API)
* **Arquitetura:** Clean Architecture, Domain-Driven Design (DDD lite), SOLID, CQRS Pattern
* **ORM e Banco:** Entity Framework Core, SQLite (Preparado via Interfaces para SQL Server)
* **Design de APIs:** RESTful, Swagger OAI, Middlewares Globais de Exceção (RFC 7807 ProblemDetails)
* **Qualidade:** FluentValidation (Injetado via Aspecto)
* **Testes:** xUnit, Moq, FluentAssertions (100% testado no escopo Application)
* **DevOps:** Docker Multi-stage, Docker Compose

---

## 🚀 Como Rodar o Projeto (Docker)

Esta aplicação foi envelopada em containers Docker para não depender da máquina hospedeira.

**1. Clone o repositório e configure as credenciais ambientais:**
```bash
git clone https://github.com/SeuUsuario/MicroservicesJWT.git
cd MicroservicesJWT

# Crie seu arquivo de ambiente e altere a assinatura secreta JWT (+32 caracteres)
cp .env.example .env
```

**2. Suba o ecossistema:**
```bash
docker compose up --build -d
```

**3. Teste as APIs no Navegador via Swagger:**
- **AuthService:** [http://localhost:5001/swagger](http://localhost:5001/swagger)
- **UserService:** [http://localhost:5002/swagger](http://localhost:5002/swagger)

---

## 📘 Autoria e Qualidade

Projeto projetado, desenhado e liderado sob as diretrizes do **Arquiteto-Chefe David Wallace Marques Ferreira**. 
Construído com suporte rigoroso à engenharia de software de ponta, focado na manutenção limpa (`Clean Code`) e blindagem de falhas.

Confira na íntegra o `docs/RelatorioArquiteturaSegura.md` para uma resenha detalhada do Arquiteto sobre as tomadas de decisões do sistema. O guia de `docs/proximosPassos/ProximosPassos.md` sugere expansões para Kafka/RabbitMQ e YARP API Gateway.
