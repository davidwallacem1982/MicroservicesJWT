# O Manifesto da Arquitetura de Microsserviços
## A Evolução Definitiva do Padrão Corporativo

Este documento consolida os princípios, raciocínios e decisões técnicas que fundamentam o desenvolvimento do **MicroservicesJWT**. Este não é apenas um guia técnico; é um manifesto da escalabilidade, segurança e independência arquitetural exigidas no mais alto nível de engenharia de software global.

---

## 1. O Fim da Era do Monolito

No passado, sistemas inteiros (Autenticação, Pagamentos, Perfis, Estoque) eram aglomerados em um único e gigante pacote de código, conectado a um único banco de dados colossal. Esse modelo — conhecido como *Monolito* — tornou-se o pior pesadelo da escalabilidade. Se o módulo de pagamentos caía, o site inteiro caía com ele. Se uma nova feature precisava ser publicada, todo o sistema parava para o deploy. Se um hacker encontrava uma brecha na tabela de comentários, ele magicamente tinha acesso a todas as senhas dos usuários, afinal, tudo estava na mesma sacola.

Nós rejeitamos esse modelo.

Ao concebermos o **MicroservicesJWT**, adotamos a mesma infraestrutura inteligente e descentralizada utilizada por corporações que não podem falhar, como **Netflix, Amazon, Uber e Nubank**.

---

## 2. A Mágica de "Database per Service" (Banco de Dados por Serviço)

A genialidade de um Microsserviço não está apenas na fragmentação do código, mas na **fragmentação hermética dos dados**. A regra inquebrantável que estabelecemos é: *"Cada serviço é dono absoluto do seu próprio banco de dados"*.

### Como isso gera uma "Armadura de Ferro" para a Empresa:
- **Blast Radius (Raio de Explosão) Fechado:** No nosso sistema, o **UserService** armazena todas as informações públicas dos usuários (como Nome, Bio, Endereço) no arquivo `user.db`. Supondo um cenário catastrófico onde um invasor subverta essa API e consiga invadir esse banco. Sabe as senhas criptografadas? **Elas sequer existem lá!** Elas moram no cofre-forte blindado do **AuthService** (`auth.db`), e o invasor simplesmente não tem como atravessar a rede e chegar lá. O ataque morre na praia. 
- **Desempenho Assassino:** Em picos de Black Friday, 80% dos Gargalos acontecem no "Login" das contas físicas e na validação dos Tokens. Se tudo fosse um Monolito, o gargalo afetaria quem está apenas tentando listar cadastros. Na nossa arquitetura inteligente, podemos colocar o poderoso AuthService num cluster escalável de 50 servidores da AWS, enquanto o calmo e brando UserService fica rotacionando com custo baixíssimo em apenas 2 servidores.

---

## 3. Jwt e a Arquitetura Stateless

Criar um ecossistema com serviços picotados e bancos diferentes levanta uma grande barreira: *"Como faço para ter certeza de que você é um Administrador sem sobrecarregar o banco de senhas a cada requisição rápida?"*

É aqui que os nossos Tokens assimétricos brilham:
1. **O Access Token** é gerado com uma assinatura de alta complexidade matemática (matrizes SHA-256) pelo nosso AuthService.
2. O AuthService assina embaixo e diz: "Eu certifico que o dono desse crachá é o `david@admin.com` da classe `Admin`, com validade de 15 minutos".
3. O frontend (ou os demais microsserviços, como o UserService) não precisam bater na porta do gigantesco cofre central toda vez. Eles simplesmente olham para o token (JWT), validam a assinatura (A chave `SecretKey` que criamos), e, caso autêntico, liberam imediatamente a porta.
4. **Resumo:** A API de Cadastro trabalha sossegada e desafogada enquanto milhares de requisições de controle acontecem simultaneamente através dos passaportes temporários.

---

## 4. O Refresh Token e as Listas Limpas de Revogação

Muitos engenheiros amadores fariam o JWT durar 7 dias. Porém, um hacker com um token desses tem o mundo inteiro em suas mãos durante 7 dias sem qualquer defesa.

Nós elevamos o estado da arte do sistema implementando um passaporte dinâmico com **Refresh Tokens Rotativos**:
- O JWT (Passaporte Rápido) dura **apenas 15 minutos**. Expirou? O usuário precisaria logar de novo.
- Mas o sistema devolve uma "Moeda de Ouro" (o *Refresh Token*), trancada no banco de dados e durável por 7 dias.
- Ao usar o Endpoint inteligente `/auth/refresh`, nós devolvemos um Access Token novinho e **invalidamos** o Refresh Token antigo entregando um novo (Rotação Pura).
- Ainda mais longe, criamos o endpoint inviolável de **Revogação (/logout)**, que joga magicamente a matrícula (`JTI`) daquele token vivo numa Blacklist imutável (A Tabela `RevokedTokens`). Qualquer token revogado tem seu acesso dizimado impiedosamente antes que qualquer código execute.

---

## 5. Implementação de Clean Architecture 

Para fazer tudo isso, seria suicídio jogar códigos complexos em pastas caóticas de Controladores e Arquivos de rotas.

A adoção estrita de **Clean Architecture** (padrão de círculos fechados do lendário arquiteto de software *Robert C. Martin*) foi não um luxo, mas o pilar mandatório:
1. **Camada de Domínio (`.Domain`):** Não conhece Bibliotecas de Redes. É onde moram as classes e Exceções puras.
2. **Camada de Aplicação (`.Application`):** É onde reside as funções mentais e o coração tático. Os cérebros dos nossos Microsserviços (`IUserRepository`, `AuthApplicationService`), desvinculados de Nuvem ou Frameworks.
3. **Camada de Infra (`.Infrastructure`):** A mão suja! Injeta SQLites, EF Cores, e gerações pesadas de bcrypt como as dependências.
4. **Camada de Apresentação (`.API`):** Onde nasceram nossos limpos, curtos e sucintos Swaggers e Controllers. Só serve para ser a recepção do hotel; delegando todo o resto para a Gestão Inteligente de Trás.

---

## 6. O Veridito Final

Microsserviços são, de fato, a evolução máxima de uma Fábrica de Softwares que precisa resistir não a milhares, mas a **milhões de usuários simultâneos** sem jamais fechar suas portas. Pílulas indestrutíveis, isoladas, interconectadas através de comunicações robustas e injeções de Dependências Inteligentes.

Um sistema criado desta forma em um ambiente de Produção como AWS ou Azure representa o ápice da inteligência computacional e garante não só uma gigantesca redução de Server-Side-Costs na Nuvem (economia financeira real), como também exime a corporação de ser refém das próprias integrações do banco de dados, abrindo espaço para desenvolvimento contínuo até por equipes inteiramente separadas. O Back End atingiu o nível de Perfeição Esculpida.

---

*Desenhado, aprovado e idealizado da base ao topo por:*

**Arquiteto-Chefe:** **David Wallace Marques Ferreira**
*Março de 2026*
