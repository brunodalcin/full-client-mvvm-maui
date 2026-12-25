# ClientHub

[![CI](https://github.com/brunodalcin/full-client-mvvm-maui/actions/workflows/ci.yml/badge.svg)](https://github.com/brunodalcin/full-client-mvvm-maui/actions/workflows/ci.yml)

*[Read in English](README.md)*

Um CRM pequeno para uma equipe de vendas: app **.NET MAUI** para Windows e Android, API **ASP.NET Core** e
**PostgreSQL**, em .NET 10.

- Clientes que passam de lead para ativo e inativo, com busca, filtro e paginação
- Linha do tempo com ligações, e-mails, reuniões e notas
- Follow-ups com prazo e responsável, e um painel do que está atrasado
- Importação de CSV que mostra todos os problemas antes de gravar qualquer coisa
- Dois perfis: agentes fazem o dia a dia; administradores também arquivam e importam

| Painel | Clientes | Cliente | Tema escuro |
|---|---|---|---|
| <img src="docs/images/dashboard.png" alt="Painel com totais e follow-ups atrasados" width="200"> | <img src="docs/images/clients.png" alt="Lista de clientes com busca, filtro e status" width="200"> | <img src="docs/images/client.png" alt="Dados do cliente, follow-ups e linha do tempo" width="200"> | <img src="docs/images/dashboard-dark.png" alt="Painel no tema escuro" width="200"> |

## Como executar

Você precisa do Docker e, para o app, do SDK do .NET 10 com o workload do MAUI.

```bash
docker compose up --build
```

A API sobe em <http://localhost:8080> com 40 clientes fictícios, e a referência dela fica em
<http://localhost:8080/scalar>.

Abra o app pelo Visual Studio (projeto `ClientHub.App`) ou, no Windows:

```bash
dotnet run --project src/ClientHub.App -f net10.0-windows10.0.19041.0
```

| Usuário de demonstração | Senha | Perfil |
|---|---|---|
| `admin@clienthub.dev` | `ClientHub#2026` | Admin |
| `agent@clienthub.dev` | `ClientHub#2026` | Agent |

Para testar a importação, entre como admin e use os arquivos de [`samples/`](samples).

O emulador Android já encontra a API no seu computador. Para um celular físico ou outro servidor, compile com
`-p:ApiAddress=https://seu-servidor/`. Fora do emulador, o Android exige HTTPS.

## Como foi construído

| Projeto | Papel |
|---|---|
| `ClientHub.Domain` | Regras de negócio, sem frameworks |
| `ClientHub.Contracts` | Formato das mensagens entre app e API |
| `ClientHub.Api` | Endpoints, autenticação, EF Core e Dapper |
| `ClientHub.App.Core` | ViewModels e cliente da API, testáveis sem dispositivo |
| `ClientHub.App` | Telas MAUI e serviços do dispositivo |

O [README em inglês](README.md#how-it-is-built) traz o diagrama e os trechos de código que mais valem a leitura.
As decisões estão registradas em [`docs/adr`](docs/adr), e o vocabulário, no [glossário](GLOSSARY.md) (em inglês).

## Testes

```bash
dotnet test tests/ClientHub.Domain.Tests
```

```bash
dotnet test tests/ClientHub.App.Core.Tests
```

```bash
dotnet test tests/ClientHub.Api.Tests
```

Os testes da API usam um PostgreSQL real, iniciado com Testcontainers. Sem Docker, defina `CLIENTHUB_TEST_DB`
com a conexão de um servidor onde eles possam criar bancos.

A cada push, a CI também usa o app Android em um emulador, tocando e digitando nas telas principais
([`android_smoke.py`](tests/ui/android_smoke.py)). O app Windows é compilado, mas as telas dele não são testadas.

## Fora do escopo

Gestão de usuários, recuperação de senha, uso offline e hospedagem. Os projetos de iOS e macOS existem, mas
nunca foram testados.
