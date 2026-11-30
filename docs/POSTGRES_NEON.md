# PostgreSQL local e Neon

O provedor ativo do backend é PostgreSQL via `Npgsql.EntityFrameworkCore.PostgreSQL`.
As migrations MySQL existentes permanecem no diretório histórico e não fazem parte
do conjunto compilado de migrations ativas.

## Desenvolvimento local

Instale PostgreSQL localmente e crie um banco vazio, por exemplo:

```text
Host=localhost;Port=5432;Database=angel_acessorios_dev;Username=postgres;Password=<senha-local>
```

Forneça a conexão por `ConnectionStrings__DefaultConnection` quando a instalação
local exigir senha. Não coloque a senha em `appsettings.json`, no Git ou em logs.

Aplicação local da estrutura:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Host=localhost;Port=5432;Database=angel_acessorios_dev;Username=postgres;Password=<senha-local>'
dotnet ef database update --project backend/LojaVirtual.csproj --startup-project backend/LojaVirtual.csproj
```

Essa migration cria apenas a estrutura. Ela não importa produtos, pedidos,
fotografias, usuários ou dados do Aiven.

## Neon

Crie um projeto/banco Neon separado para produção e configure no ambiente de
execução somente:

- `ConnectionStrings__DefaultConnection`: connection string PostgreSQL do Neon;
- `ASPNETCORE_ENVIRONMENT`: `Production`;
- `DataProtection__CertificateBase64` e `DataProtection__CertificatePassword`;
- credenciais próprias do Mercado Pago, Melhor Envio, Cloudinary e Resend;
- `Storefront__BaseUrl` e `Cors__AllowedOrigins__0` com os domínios produtivos.

Use SSL na conexão do Neon, preferencialmente com a string fornecida pelo painel
do Neon (`Ssl Mode=Require` quando necessário). A connection string deve ser
configurada como secret, nunca versionada.

Antes do primeiro uso produtivo, aplique somente a migration PostgreSQL ativa em
uma base vazia, valide o health check e execute o provisionamento interativo:

```powershell
dotnet run --project backend/LojaVirtual.csproj -- --provision-admin
```

Esse comando solicita o e-mail e a senha no terminal, cria a role `Admin` e não
aceita elevar automaticamente um usuário existente.

## Neon Free

O worker de notificações consulta a outbox no intervalo configurado em
`OrderNotifications__PollIntervalSeconds` (30 segundos por padrão e mínimo de 15)
e o fluxo de recuperação de pedidos possui rate limit. Não criar jobs SQL, polling
externo ou tarefas de manutenção frequentes sem necessidade. O health check não
aplica migrations.

Monitore o uso do projeto Neon e mantenha limpeza/expiração de cache e outbox como
tarefas administrativas controladas, não como cron de alta frequência.

## Recursos que permanecem separados

- O banco Aiven/MySQL não é excluído nem alterado por esta migração.
- Produtos e pedidos antigos não são importados.
- As fotografias do Cloudinary não são removidas.
- Mercado Pago, Melhor Envio, notificações, Identity e Data Protection continuam
  fazendo parte do modelo PostgreSQL inicial.
