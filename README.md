# O que 173 mil terremotos revelam sobre a Terra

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

1. **Dados:** API pública do [USGS](https://earthquake.usgs.gov/fdsnws/event/1/), baixados ano a ano porque cada consulta devolve no máximo 20 mil eventos.
2. **Lei de Gutenberg-Richter:** expoente b estimado por máxima verossimilhança (método de Aki) com os terremotos de magnitude 5 ou mais, faixa em que o catálogo é completo.
3. **Energia:** estimada pela magnitude, com a relação clássica log₁₀ E = 1,5 M + 4,8.
4. **Lei de Omori:** ajuste de n(t) = K / (t + c)ᵖ às réplicas de Tōhoku num raio de 600 km.
5. **Andes:** profundidade × longitude dos terremotos entre 18° e 26° sul.

O passo a passo, com as explicações, está em [`analise.ipynb`](analise.ipynb).

## Rodar no seu computador

```bash
pip install -r requirements.txt
jupyter lab analise.ipynb
```

Na primeira execução o notebook baixa cerca de 30 MB do USGS para a pasta `dados/`, o que leva por volta de um minuto.

## Limitações

O catálogo mistura escalas de magnitude (a usada nos terremotos menores satura perto de 6,5), a magnitude a partir da qual ele é completo varia com a região, e a fórmula de energia é uma aproximação. Mais detalhes no fim do notebook.

## Fontes

- U.S. Geological Survey, Earthquake Hazards Program. *ANSS Comprehensive Earthquake Catalog (ComCat)*. Domínio público.
- Natural Earth. *Coastline 1:110m*. Domínio público.
- Gutenberg, B. & Richter, C. F. (1944). *Frequency of earthquakes in California*. Bull. Seismol. Soc. Am. 34, 185–188.
- Aki, K. (1965). *Maximum likelihood estimate of b in the formula log N = a − bM and its confidence limits*. Bull. Earthquake Res. Inst. 43, 237–239.
- Utsu, T. (1961). *A statistical study on the occurrence of aftershocks*. Geophys. Mag. 30, 521–605.
