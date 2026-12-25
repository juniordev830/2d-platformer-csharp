# 2D Platformer C#

**Navegação** · [Visão geral](#visão-geral) · [Tecnologias e arquitetura](#tecnologias-e-arquitetura) · [Estrutura do projeto](#estrutura-do-projeto) · [Código e estudo](docs/ENGENHARIA_REVERSA.md)

## Visão geral

A versão local 0.1.0 deste repositório contém um protótipo de engine 2D com física básica, gravidade, salto e detecção de colisão por bounding box (AABB). O projeto foi implementado em C# com .NET 8 e serve como estudo de mecânica de jogo, otimização de hot path e lógica de colisão.

## Tecnologias e arquitetura

- Linguagem: C#
- Runtime: .NET 8
- Aplicação: console app (`OutputType=Exe`)
- Estruturas principais:
  - `Vector2D` — vetor 2D imutável para física e movimentação
  - `Rect` — retângulo para colisão e limites
  - `Player` — posicionamento, velocidade, salto e estado do personagem
  - `GameSimulation` — fluxo principal de execução da simulação

## Mapa de arquitetura

<!-- mapa-arquitetura: referencia-2026-12-17 -->
```mermaid
flowchart TD
  subgraph painel["2D PLATFORMER · SIMULAÇÃO NO CONSOLE"]
    direction TB
    entrada("Argumentos e seleção de formato<br/>Program.cs")
    simulador("Simulação e texto/CSV/JSON<br/>GameSimulation.cs")
    jogador("Estado, gravidade e salto<br/>Player.cs")
    caixa("Hitbox e plataformas<br/>Rect.cs")
    vetor("Posição e velocidade<br/>Vector2D.cs")
    entrada --> simulador --> jogador
    simulador -->|plataformas e contato| caixa
    jogador --> caixa
    jogador --> vetor
  end
  style painel fill:#e4e8fb,stroke:#9b8cba,color:#232642
  classDef card fill:#f1f3ff,stroke:#8b80ad,color:#222440,stroke-width:1.4px
  class entrada,simulador,jogador,caixa,vetor card
  linkStyle default stroke:#51466e,stroke-width:2px
```

O [programa de console](Program.cs) chama a [simulação](GameSimulation.cs), que usa as [regras do jogador](Player.cs), [retângulos de colisão](Rect.cs) e [vetores](Vector2D.cs). A execução imprime quadros; não há renderização gráfica.

## Estrutura do projeto

- `Program.cs` — entrada da aplicação
- `GameSimulation.cs` — loop principal da simulação
- `Player.cs` — lógica do player
- `Vector2D.cs` — tipo matemático de vetor
- `Rect.cs` — tipo de colisão
- `PlatformerGame.csproj` — configuração do projeto .NET
- `.gitignore` — arquivos locais gerados pelo ambiente e IDE
- `README.md` — documentação do projeto
- `docs/AUDITORIA_TECNICA.md` — relatório técnico de auditoria
- `tests/PlatformerGame.Tests/` — testes automatizados da lógica principal

## Pré-requisitos

- .NET SDK 8.0 ou superior
- Ambiente compatível com .NET 8

## Como executar

```bash
dotnet build
dotnet run --project PlatformerGame.csproj
```

Sem argumentos, são exibidos oito quadros. Para observar outro intervalo, passe
`--frames N` com um número de 1 a 600; use `--help` para ver a sintaxe.

```bash
dotnet run --project PlatformerGame.csproj -- --frames 12
```

Use `--jump-frame N` para mudar o quadro em que o salto é solicitado. Por
exemplo, no quadro 3 o comando chega antes do pouso e usa o buffer de salto.
Com `--jump-frame 0`, nenhum salto é solicitado, o que permite comparar as duas
trajetórias. Sem a opção, o comando continua no quadro 4. Um quadro explícito
diferente de zero deve estar dentro do intervalo da simulação.

```bash
dotnet run --project PlatformerGame.csproj -- --frames 5 --jump-frame 3
dotnet run --project PlatformerGame.csproj -- --frames 5 --jump-frame 0
```

A simulação de console inclui duas plataformas sobrepostas em altura. Quando os pés cruzam ambas no mesmo quadro de queda, o personagem pousa na primeira superfície cruzada, independentemente da ordem das plataformas. Uma plataforma sem sobreposição horizontal positiva, inclusive de largura zero, não impede o pouso na seguinte.

Para comparar trajetórias em planilhas e scripts, acrescente `--csv`:

```bash
dotnet run --project PlatformerGame.csproj -- --frames 4 --jump-frame 3 --csv
```

A saída contém somente o cabeçalho e uma linha por quadro. As colunas
são `frame,x,y,vertical_velocity,grounded,landed`; números usam ponto
decimal independentemente do idioma do sistema. A física e as opções
de salto são as mesmas do modo texto. O comando não cria arquivos.

Para comparar resultados sem imprimir todos os quadros, use `--summary` (JSON).
Retorna a quantidade de quadros, quantos quadros resolveram contato com uma
plataforma (`contactFrames`, não o número de saltos), posição final, velocidade
vertical e estado no chão. Não combine com `--csv`.

```bash
dotnet run --project PlatformerGame.csproj -- --frames 4 --jump-frame 3 --summary
```

## Precisão das colisões

`Rect.Intersects` exige uma interseção de largura e altura estritamente
positivas. Retângulos de área zero, contatos apenas de borda e dimensões
que se tornam indistinguíveis pela precisão de `float` não contam como
colisões AABB. Isso não altera a regra de pouso unidirecional: uma
plataforma com largura representável positiva pode ter altura zero e
continuar sendo uma superfície de pouso.

## Pacote de validação local

Requer SDK .NET 8 e Python 3 para montar o ZIP; a execução da DLL necessita
apenas do runtime .NET 8 instalado separadamente.

```bash
dotnet publish PlatformerGame.csproj -c Release --no-self-contained -p:UseAppHost=false -o /tmp/platformer-publicado
python3 tools/package_release.py /tmp/platformer-publicado platformer-0.1.0.zip
python3 tools/test_package.py platformer-0.1.0.zip
```

O pacote inclui somente a DLL da aplicação, metadados do runtime, fontes,
testes e documentação explicitamente selecionados; não inclui .NET ou
pacotes de teste. O manifesto SHA-256 permite conferir o conteúdo e a
CI compara duas construções no mesmo ambiente. O script não sobrescreve
arquivos existentes. Extraia em uma pasta nova e execute
`dotnet app/PlatformerGame.dll --summary`; preserve o ZIP da versão
anterior para retorno. Não existe licença autoral explícita neste
repositório; distribuição comercial permanece pendente de decisão do
proprietário. Nenhuma publicação automática é realizada.

## Como executar os testes

```bash
dotnet test tests/PlatformerGame.Tests/PlatformerGame.Tests.csproj
```

## Observações importantes

- O projeto não expõe autenticação, APIs HTTP, banco de dados, credenciais ou serviços externos.
- Não há dados sensíveis ou segredos de produção no contexto atual.
- A lógica do jogo está dividida em componentes menores, melhorando leitura e manutenção.

## Limitações conhecidas

- O código é voltado para protótipo e não para produto de alto porte.
- O workflow de CI executa build e testes em pushes e pull requests.
- A suíte de testes cobre vetores, colisões AABB, validação de dimensões, gravidade, aterrissagem e salto.
- O uso de `float` é adequado ao protótipo, mas pode exigir validações adicionais em cenários mais exigentes.

## Próxima evolução recomendada

A próxima etapa mais útil é manter a suíte de testes automatizados para regressões de comportamento e desempenho.

## Resposta de salto com buffer de entrada

O protótipo agora mantém por até **0,12 segundo** um comando de salto feito quando o personagem ainda está no ar. Se ele aterrissar dentro desse intervalo, o salto é disparado automaticamente a partir da superfície da plataforma. Isso facilita comandos feitos momentos antes do contato.

A regra foi incluída em `Player.cs`, com testes xUnit em `JumpBufferTests.cs` cobrindo salto imediato, janela válida, expiração, atualização de tempo zero, estados inválidos e preservação do estado se houver overflow da física. A velocidade e a gravidade originais não foram alteradas.

**Limite:** trata-se de *jump buffering*, não de *coyote time* (saltar após sair da borda). A cada quadro de física, o contato precisa ser confirmado novamente. Se o personagem saiu da borda, apertar salto no ar registra o comando, mas não provoca um salto imediato. Mover para fora da última superfície confirmada invalida o apoio na hora, mesmo antes da próxima atualização de gravidade. Encostar só na borda não conta; voltar sozinho não confirma o pouso. O jogo segue como simulação de console, sem renderização interativa ou controles completos de plataforma.

## Validação e manutenção

Consulte o [guia técnico de validação](docs/GUIA_DE_VALIDACAO.md) antes de alterar o código: ele reúne os comandos, casos de regressão e limites atuais do projeto.

## Código e roteiro de estudo

Como separaria um erro de integração de movimento de um erro no teste de colisão? O [guia de engenharia reversa](docs/ENGENHARIA_REVERSA.md) reúne o mapa dos módulos e uma pergunta técnica baseada no projeto.

Mantido por [João Junior](https://github.com/juniordev830).
