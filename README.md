# CriarCamposBaseadoEmRetornoDeAPIDynamics

Aplicação de console em **C# / .NET 8** que consome o JSON retornado por uma API HTTP e cria, automaticamente, os campos correspondentes em uma entidade do **Microsoft Dynamics 365 / Dataverse**, adicionando-os também a uma solução (Solution) específica.

> O nome do projeto é autoexplicativo: ao bater o olho no repositório já se sabe exatamente o que ele faz.

---

## O que o projeto faz

1. Faz uma requisição HTTP `GET` autenticada (Basic Auth) a uma API configurada.
2. Lê o JSON retornado — onde cada propriedade representa um campo que deve existir na entidade do Dynamics.
3. Mapeia cada tipo de valor JSON para um tipo de atributo do Dataverse.
4. Cria os campos na entidade configurada, com `SchemaName`, `DisplayName` e demais propriedades.
5. Adiciona cada campo criado à Solution informada.
6. Publica (`PublishAllXml`) a entidade para que os campos fiquem disponíveis.

### Mapeamento de tipos JSON → Dataverse

| Tipo JSON         | Tipo de atributo no Dataverse            |
| ----------------- | ---------------------------------------- |
| `Array`           | `Memo` (texto longo)                     |
| `Integer`         | `Integer`                                |
| `Float`           | `Money` (com precisão configurável)      |
| `String` (data)   | `DateTime` (formato `DateAndTime`)       |
| `String` (outros) | `Text`                                   |
| `null`            | `Text`                                   |
| outros            | ignorado (gera log de aviso)             |

---

## Estrutura do projeto

```
CriarCamposBaseadoEmRetornoDeAPIDynamics/
├── CriarCamposBaseadoEmRetornoDeAPIDynamics.csproj
├── Program.cs
├── README.md
├── appsettings.json
├── appsettings.Development.json
├── Configuration/
│   ├── ApiOptions.cs           // Opções da API externa
│   ├── DynamicsOptions.cs      // Opções do Dataverse
│   └── FieldOptions.cs         // Opções dos campos (tamanhos, precisão, etc.)
├── Services/
│   ├── IApiService.cs          // Contrato do cliente HTTP
│   ├── ApiService.cs           // Implementação com HttpClient injetado
│   ├── IDynamicsService.cs     // Contrato de comunicação com o Dynamics
│   ├── DynamicsService.cs      // Criação/publicação de campos no Dataverse
│   └── FieldTypeMapper.cs      // Resolve o tipo do campo a partir do JSON
└── Workers/
    └── FieldCreationWorker.cs  // BackgroundService que orquestra o fluxo
```

---

## Pré-requisitos

- **.NET SDK 8.0** ou superior
- Acesso a um ambiente **Microsoft Dataverse / Dynamics 365**
- Credenciais (OAuth) de um usuário com permissão para criar atributos na entidade alvo
- Acesso à API que será consumida

---

## Configuração

As configurações ficam em `appsettings.json` (e `appsettings.Development.json` para sobrescritas locais). Para credenciais sensíveis, use **User Secrets** (recomendado em desenvolvimento) ou variáveis de ambiente.

### Seções do `appsettings.json`

| Seção           | Chave                | Descrição                                                                 |
| --------------- | -------------------- | ------------------------------------------------------------------------- |
| `Dynamics`      | `ConnectionString`   | String de conexão OAuth do Dataverse (`AuthType=OAuth;Url=...`)           |
| `Dynamics`      | `SolutionUniqueName` | Nome único da Solution que receberá os novos campos                       |
| `Dynamics`      | `EntityName`         | Nome lógico (schema) da entidade que receberá os campos                   |
| `Dynamics`      | `FieldPrefix`        | Prefixo do publisher aplicado ao `SchemaName` (ex.: `prefix_`)            |
| `Api`           | `BaseUrl`            | URL base da API                                                           |
| `Api`           | `Endpoint`           | Caminho do endpoint (concatenado à `BaseUrl`)                             |
| `Api`           | `Username`           | Usuário para Basic Auth                                                   |
| `Api`           | `Password`           | Senha para Basic Auth                                                     |
| `FieldOptions`  | `DefaultTextMaxLength` | Tamanho padrão de campos `Text` (padrão 100)                            |
| `FieldOptions`  | `DefaultMemoMaxLength` | Tamanho padrão de campos `Memo` (padrão 2000)                           |
| `FieldOptions`  | `MoneyPrecision` / `MoneyScale` | Precisão e escala dos campos `Money` (padrão 8/2)              |
| `FieldOptions`  | `MoneyMinValue` / `MoneyMaxValue` | Valores mínimo e máximo dos campos `Money`                   |
| `FieldOptions`  | `LocaleCode`         | Código de idioma do `DisplayName` (padrão 1046 — Português Brasileiro)     |

### Configurando credenciais via User Secrets (recomendado)

```bash
cd CriarCamposBaseadoEmRetornoDeAPIDynamics
dotnet user-secrets set "Dynamics:ConnectionString" "AuthType=OAuth;Url=https://sua-org.crm.dynamics.com;Username=seu-usuario@org.com;Password=sua-senha;LoginPrompt=Auto;"
dotnet user-secrets set "Api:Username" "seu-usuario-api"
dotnet user-secrets set "Api:Password" "sua-senha-api"
```

> Os User Secrets são ativados automaticamente quando o ambiente é `Development`.

### Configurando via variáveis de ambiente (produção)

```bash
export Dynamics__ConnectionString="AuthType=OAuth;Url=...;Username=...;Password=..."
export Api__Username="..."
export Api__Password="..."
```

> O `__` (duplo sublinhado) substitui o `:` na hierarquia de seções.

---

## Como executar

```bash
cd CriarCamposBaseadoEmRetornoDeAPIDynamics
dotnet restore
dotnet run
```

A aplicação inicia, conecta no Dynamics, busca o JSON na API configurada, cria os campos na entidade indicada, adiciona-os à Solution e publica a entidade.

---

## Exemplo de payload da API

```json
{
  "NomeCompleto": "João da Silva",
  "Idade": 35,
  "Salario": 8500.50,
  "DataAdmissao": "2024-03-15T00:00:00",
  "Observacoes": [ "Linha 1", "Linha 2" ],
  "Telefone": null
}
```

A partir desse JSON, a aplicação cria, na entidade configurada, os seguintes campos:

| `SchemaName`             | Tipo Dataverse | Observação                                       |
| ------------------------ | -------------- | ------------------------------------------------ |
| `prefix_nomecompleto`    | Text (100)     | Valor: `"João da Silva"` → string comum         |
| `prefix_idade`           | Integer        | Valor numérico inteiro                           |
| `prefix_salario`         | Money          | Precisão/escala configuráveis                    |
| `prefix_dataadmissao`    | DateTime       | String parseável como `DateTime`                 |
| `prefix_observacoes`     | Memo (2000)    | Array JSON → campo de texto longo                |
| `prefix_telefone`        | Text (100)     | `null` → tratado como string padrão              |

---

## Boas práticas aplicadas

- **Configuração externa** via `IOptions<T>` com validação de `DataAnnotations` na inicialização.
- **Injeção de dependência** com host genérico do `Microsoft.Extensions.Hosting`.
- **`HttpClient` injetado** via `IHttpClientFactory` (evita o problema de socket exhaustion).
- **Logging estruturado** com `ILogger<T>` em todos os serviços.
- **Interfaces** (`IApiService`, `IDynamicsService`) para isolar dependências e facilitar testes.
- **Separação de responsabilidades** entre configuração, serviços e worker de orquestração.
- **Tratamento de erros por campo** — uma falha pontual não interrompe a criação dos demais.
- **Resumo final** com contadores de campos criados, ignorados e com falha.

---

## Observações

- Os campos são criados com `RequiredLevel = None` (opcional). Ajuste no `DynamicsService` se precisar obrigatoriedade.
- O `SchemaName` é gerado como `prefix_` + nome do campo em minúsculas (ex.: `prefix_nomecompleto`).
- O `DisplayName` recebe o nome original da propriedade JSON.
- Para que alterações em um campo específico sejam publicadas, é necessário chamar `PublishXmlRequest` (não contemplado por padrão).
