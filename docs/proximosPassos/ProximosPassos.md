# Próximos Passos Opcionais (Evolução da Arquitetura)

A base do **MicroservicesJWT** está finalizada com JWT, Clean Architecture, testes unitários e Docker. No entanto, para uma aplicação de nível corporativo e de alto tráfego (Enterprise-grade), a arquitetura pode ser evoluída.

Abaixo estão os próximos passos opcionais (não obrigatórios) recomendados para escalar e amadurecer a solução:

---

## 1. Trocar SQLite por SQL Server nos `appsettings` de produção

Atualmente, o projeto utiliza o SQLite para facilitar o desenvolvimento local e a portabilidade. Para um ambiente de produção real, é altamente recomendado migrar para um banco de dados relacional robusto.

**Como implementar:**

- Adicionar o pacote NuGet `Microsoft.EntityFrameworkCore.SqlServer` nos projetos `.Infrastructure`.
- No arquivo `appsettings.Production.json`, alterar a _Connection String_ para apontar para o SQL Server.
- Atualizar a configuração de Injeção de Dependência (`DependencyInjection.cs`) para usar `UseSqlServer` em vez de `UseSqlite`.
- Gerar novas _Migrations_ específicas para o novo Provider.

---

## 2. Adicionar RabbitMQ para comunicação assíncrona entre serviços

No cenário atual, o `UserService` e o `AuthService` operam de forma independente. Porém, eventos que ocorrem em um serviço podem precisar refletir no outro (ex: Se um usuário for deletado no `UserService`, ele deve ser revogado no `AuthService`).

**Como implementar:**

- Subir um container do `RabbitMQ` no `docker-compose.yml`.
- Criar uma biblioteca compartilhada (ex: `Common.Messaging`) contendo os contratos de Eventos (Event Sourcing).
- Utilizar a biblioteca **MassTransit** para configurar Publicadores (_Publishers_) e Consumidores (_Consumers_).
- Quando um usuário for deletado/desativado no UserService, publicar o evento `UserDeactivatedEvent`. O AuthService consome esse evento e toma a ação necessária de revogar sessões ativas (Refresh Tokens e Access Tokens).

---

## 3. Adicionar API Gateway (YARP ou Ocelot)

Com múltiplos microsserviços rodando em portas/endereços diferentes (5001, 5002), clientes HTTP (Front-ends, Mobiles) teriam a complexidade de conhecer todos esses IPs. Um API Gateway atua como um "Porteiro Único" simplificando isso.

**Como implementar:**

- Criar um novo projeto ASP.NET Core vazio chamado `ApiGateway`.
- Instalar o pacote do **YARP (Yet Another Reverse Proxy)**.
- Configurar o roteamento no `appsettings.json` para que as rotas `/api/auth/*` sejam encaminhadas para o `AuthService` e `/api/users/*` para o `UserService`.
- Opcionalmente, delegar a validação do JWT diretamente no Gateway (Rate Limiting, Autenticação de Borda), antes da requisição sequer tocar nos microsserviços de baixo.

---

## 4. Criar pipeline CI/CD (GitHub Actions)

A automação de entrega contínua garante que todo código adicionado no repositório mantenha a integridade da aplicação.

**Como implementar:**

- Criar a pasta `.github/workflows` e adicionar o arquivo `ci-cd.yaml`.
- Configurar steps para:
  1. Compilar toda a solução (`dotnet build`).
  2. Executar baterias automatizadas de testes (`dotnet test`).
  3. Verificar a qualidade do código (Sonarqube ou linter do C#).
  4. Realizar o Build das imagens Docker (`docker build`).
  5. Enviar as imagens para um Registry como Docker Hub, GitHub Container Registry (GHCR) ou AWS ECR.

---

## 5. Adicionar testes de integração (WebApplicationFactory)

Os Testes Unitários criados mockam o banco de dados (usando `Moq`) e focam nas lógicas de negócio dos _Services_. Testes de Integração testam as requisições fluindo da ponta do Controller até o banco de dados real-em-memória.

**Como implementar:**

- Configurar os projetos de testes adicionando as referências para `Microsoft.AspNetCore.Mvc.Testing`.
- Criar instâncias do servidor via `WebApplicationFactory<Program>`, configurando um banco **SQLite In-Memory** apenas para os testes.
- Escrever testes que façam chamadas REST (usando o `HttpClient` do mock-server) batendo direto nos endpoints da Controller e validando os _HttpStatusCodes_ de retorno (200 OK, 401 Unauthorized, etc).

---

_Desenhado, aprovado e idealizado da base ao topo por:_

**Arquiteto-Chefe:** **David Wallace Marques Ferreira**
_Março de 2026_
