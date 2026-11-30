# O que 173 mil terremotos revelam sobre a Terra

[![CI](https://github.com/ixdarlan/terremotos-usgs/actions/workflows/ci.yml/badge.svg)](https://github.com/ixdarlan/terremotos-usgs/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10%20LTS-512bd4)
[![Código: MIT](https://img.shields.io/badge/c%C3%B3digo-MIT-blue)](LICENSE)
[![Texto e figuras: CC BY 4.0](https://img.shields.io/badge/texto%20e%20figuras-CC%20BY%204.0-lightgrey)](LICENSE-CONTEUDO.md)

Todos os terremotos de magnitude 4,5 ou mais registrados pelo USGS entre 2000 e 2024, e cinco descobertas que saem direto dos números.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/mapa-escuro.png">
  <img alt="Mapa-múndi centrado no Pacífico com 173 mil terremotos, que formam linhas ao longo das bordas das placas tectônicas" src="figuras/mapa-claro.png">
</picture>

## O que os dados mostram

- **Os terremotos desenham as placas tectônicas.** Os profundos, abaixo de 300 km, só aparecem onde uma placa mergulha sob outra: Japão, Indonésia, Tonga e Fiji, Andes.
- **Cada ponto de magnitude deixa os terremotos cerca de 12 vezes mais raros** (lei de Gutenberg-Richter, b = 1,09): são quase 1.800 por ano acima de magnitude 5 e um a cada 12 anos acima de 9.
- **A energia é dos gigantes.** Sumatra (2004) e Tōhoku (2011) liberaram 38% da energia de 25 anos. Tudo abaixo de magnitude 7, que são 99,8% dos eventos, somou só 8%.
- **As réplicas caem como 1/t.** Depois de Tōhoku, a taxa de réplicas seguiu a lei de Omori, de 1894, com expoente p = 1,00 ± 0,03.
- **Uma placa mergulha a mais de 600 km sob a América do Sul** e chega a passar por baixo do Acre.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/gutenberg-richter-escuro.png">
  <img alt="Número de terremotos por ano acima de cada magnitude, em escala logarítmica, alinhado numa reta" src="figuras/gutenberg-richter-claro.png">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/energia-escuro.png">
  <img alt="Barra dividida: Sumatra 2004 com 19% da energia, Tōhoku 2011 com 19%, os 8 seguintes com 21% e os outros 173 mil terremotos com 41%" src="figuras/energia-claro.png">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/omori-escuro.png">
  <img alt="Réplicas por dia depois do terremoto de Tōhoku, caindo ao longo do ano seguinte conforme a lei de Omori" src="figuras/omori-claro.png">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="figuras/andes-escuro.png">
  <img alt="Profundidade dos terremotos entre 18 e 26 graus sul: uma rampa que desce do Pacífico para baixo dos Andes, com um grupo isolado a mais de 500 km" src="figuras/andes-claro.png">
</picture>

## Como foi feito

1. **Dados:** API pública do [USGS](https://earthquake.usgs.gov/fdsnws/event/1/), baixados ano a ano porque cada consulta devolve no máximo 20 mil eventos. A análise usa uma cópia congelada desses downloads (veja [Reprodutibilidade](#reprodutibilidade)).
2. **Lei de Gutenberg-Richter:** expoente b estimado por máxima verossimilhança (Aki, 1965), com a correção de meio intervalo para magnitudes arredondadas (Utsu, 1965), usando os terremotos de magnitude 5 ou mais, faixa em que o catálogo é completo.
3. **Energia:** estimada pela magnitude, com a relação de Gutenberg e Richter (1956), log₁₀ E = 1,5 M + 4,8.
4. **Lei de Omori:** ajuste de n(t) = K / (t + c)ᵖ às réplicas de Tōhoku num raio de 600 km, por mínimos quadrados no logaritmo das taxas (Levenberg-Marquardt).
5. **Andes:** profundidade × longitude dos terremotos entre 18° e 26° sul.

O código está em C# (.NET 10). [`src/Terremotos/Analise.cs`](src/Terremotos/Analise.cs) segue a mesma ordem do texto acima.

## Como reproduzir

Os passos abaixo refazem toda a análise a partir da cópia congelada dos dados e devem chegar exatamente aos números deste README. Não é preciso internet depois do passo 2.

### 1. Instale o SDK do .NET 10

O projeto usa o SDK **10.0.404 ou mais novo da série 10.0** (fixado em [`global.json`](global.json)).

| Sistema | Como instalar |
| --- | --- |
| Windows | `winget install Microsoft.DotNet.SDK.10` |
| macOS | `brew install --cask dotnet-sdk` |
| Linux (Ubuntu) | `sudo apt-get install -y dotnet-sdk-10.0` |
| Qualquer um | instalador em <https://dotnet.microsoft.com/download/dotnet/10.0> |

Confira num terminal novo:

```bash
dotnet --version
```

A resposta deve começar com `10.0.` e ser 10.0.404 ou maior.

### 2. Baixe o repositório

```bash
git clone https://github.com/ixdarlan/terremotos-usgs.git
cd terremotos-usgs
```

Sem Git, use **Code → Download ZIP** no GitHub e descompacte. Todos os comandos seguintes são rodados de dentro da pasta `terremotos-usgs`.

### 3. Confira os dados

```bash
dotnet run --project src/Terremotos.Cli -- verificar
```

A primeira execução baixa os pacotes do NuGet e compila (cerca de um minuto). O esperado é:

```
✓ 3 arquivos de dados conferidos com o manifesto
```

Isso garante que os arquivos em `dados/` são os mesmos usados no README (hash SHA-256 conferido com [`dados/manifesto.json`](dados/manifesto.json)).

### 4. Rode os testes

```bash
dotnet test
```

O esperado é `Aprovado!` com 48 testes e nenhuma falha. Os testes conferem os estimadores com dados sintéticos de resposta conhecida e recalculam cada número deste README.

### 5. Refaça a análise

```bash
dotnet run --project src/Terremotos.Cli -- analisar
```

Mostra as seções da análise na ordem do texto, com as tabelas. Confira, por exemplo:

```
173.122 eventos no catálogo, dos quais 173.042 são terremotos
b = 1,09 ± 0,01  →  cada ponto de magnitude a mais: 12,4 vezes menos terremotos
Os dois maiores:                 38%
Expoente de Omori: p = 1,00 ± 0,03
3.245 terremotos entre 18° e 26° sul
```

### 6. Desenhe as figuras

```bash
dotnet run --project src/Terremotos.Cli -- figuras
```

Regrava as dez imagens de `figuras/` (cinco figuras, temas claro e escuro). Com Git, `git status` deve mostrar no máximo pequenas diferenças de pixel entre sistemas operacionais. O texto e os dados das figuras são os mesmos.

### 7. (Opcional) Refaça com o catálogo de hoje

```bash
dotnet run --project src/Terremotos.Cli -- atualizar
```

Baixa tudo de novo da API do USGS (cerca de 30 MB, meio minuto), regrava `dados/` e o manifesto e avisa se alguma consulta mudou. Como o USGS revisa o catálogo, os números podem passar a diferir um pouco dos do README. Para voltar à cópia original, use `git checkout dados/`.

### Resumo dos comandos

| Comando | O que faz |
| --- | --- |
| `verificar` | confere os arquivos de `dados/` com o manifesto |
| `analisar` | mostra todos os resultados: as tabelas e os números deste README |
| `figuras` | desenha as cinco figuras em `figuras/`, nos temas claro e escuro |
| `tudo` | `analisar` + `figuras` |
| `atualizar` | baixa tudo de novo do USGS (cerca de 30 MB, meio minuto) e regrava a cópia congelada |

Todos rodam com `dotnet run --project src/Terremotos.Cli -- <comando>`. Os testes rodam com `dotnet test`.

A primeira versão da análise foi um notebook em Python. Ela está no histórico do Git, e a versão em C# chega aos mesmos números.

## Reprodutibilidade

- **Dados congelados.** O USGS revisa o catálogo de tempos em tempos. Por isso os dados usados estão em `dados/` (8 MB comprimidos), e [`dados/manifesto.json`](dados/manifesto.json) guarda a URL de cada consulta, a data do download e o hash SHA-256 de cada arquivo. Toda leitura confere o hash e avisa se algo mudou.
- **Versões travadas.** O SDK está fixado em [`global.json`](global.json), e as versões dos pacotes em [`Directory.Packages.props`](Directory.Packages.props) e nos `packages.lock.json`.
- **Mesma aparência em qualquer máquina.** As figuras usam a fonte Inter, que vem no repositório (`fontes/`, licença OFL) e é desenhada com SkiaSharp.
- **Conferência automática.** A cada envio ao GitHub, o [CI](.github/workflows/ci.yml) confere os dados, roda os testes, refaz a análise e as figuras e verifica a formatação.

## Estrutura

```
dados/                  cópia congelada do catálogo + manifesto com os hashes
figuras/                as figuras do README (claro e escuro)
fontes/                 Inter (OFL)
src/Terremotos/         biblioteca: dados, sismologia, mapa, figuras, relatório
src/Terremotos.Cli/     linha de comando (verificar, analisar, figuras, atualizar)
testes/Terremotos.Testes/  testes xUnit
```

## Limitações

O catálogo mistura escalas de magnitude: os menores costumam vir em magnitude de ondas de corpo (mb), que satura perto de 6,5, e os maiores em magnitude de momento (Mw). A magnitude a partir da qual ele é completo varia com a região e a época, e a fórmula de energia é uma aproximação. Nas primeiras horas depois de um grande terremoto, muitas réplicas se perdem no meio das ondas do choque principal.

## Como citar

Use o botão **Cite this repository** do GitHub (gerado a partir de [`CITATION.cff`](CITATION.cff)). As referências estão em BibTeX em [`referencias.bib`](referencias.bib).

## Licença

Código sob [MIT](LICENSE); texto e figuras sob [CC BY 4.0](LICENSE-CONTEUDO.md). Os dados do USGS e do Natural Earth são de domínio público.

## Fontes

- U.S. Geological Survey, Earthquake Hazards Program (2017). *Advanced National Seismic System (ANSS) Comprehensive Catalog of Earthquake Events and Products*. [doi:10.5066/F7MS3QZH](https://doi.org/10.5066/F7MS3QZH). Domínio público.
- Natural Earth. *Coastline 1:110m*, versão 5.1.2. Domínio público.
- Aki, K. (1965). *Maximum likelihood estimate of b in the formula log N = a − bM and its confidence limits*. Bull. Earthquake Res. Inst. 43, 237–239.
- Gutenberg, B. & Richter, C. F. (1944). *Frequency of earthquakes in California*. Bull. Seismol. Soc. Am. 34(4), 185–188. [doi:10.1785/BSSA0340040185](https://doi.org/10.1785/BSSA0340040185)
- Gutenberg, B. & Richter, C. F. (1956). *Magnitude and energy of earthquakes*. Annali di Geofisica 9, 1–15. [doi:10.4401/ag-5590](https://doi.org/10.4401/ag-5590)
- Omori, F. (1894). *On the after-shocks of earthquakes*. Journal of the College of Science, Imperial University of Tokyo 7, 111–200.
- Utsu, T. (1961). *A statistical study on the occurrence of aftershocks*. Geophys. Mag. 30, 521–605.
- Utsu, T. (1965). *A method for determining the value of b in a formula log n = a − bM showing the magnitude-frequency relation for earthquakes*. Geophys. Bull. Hokkaido Univ. 13, 99–103.
