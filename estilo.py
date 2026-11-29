"""
Estilo dos gráficos deste repositório.

Cada gráfico é desenhado duas vezes, no tema claro e no escuro, e salvo em
figuras/<nome>-claro.png e figuras/<nome>-escuro.png. O README usa as duas
versões para acompanhar o tema do GitHub; no notebook aparece a versão clara.
"""
from pathlib import Path

import matplotlib.pyplot as plt
import numpy as np
from matplotlib.ticker import FuncFormatter

PASTA_FIGURAS = Path("figuras")

TEMAS = {
    "claro": {
        "fundo": "#ffffff",
        "texto": "#191919",
        "texto2": "#666666",
        "grade": "#e7e7e7",
        "eixo": "#c2c2c2",
        "apagado": "#cfcfcf",
        "azul": "#257de0",
        "laranja": "#f47230",
        "verde": "#00b894",
        "amarelo": "#f2a600",
        "rampa": ["#84b9f3", "#257de0", "#0f4a96"],
    },
    "escuro": {
        "fundo": "#0d1117",
        "texto": "#efefef",
        "texto2": "#9c9c9c",
        "grade": "#21262d",
        "eixo": "#474d57",
        "apagado": "#3b4250",
        "azul": "#338ced",
        "laranja": "#e76624",
        "verde": "#00a888",
        "amarelo": "#d28e05",
        "rampa": ["#1757ac", "#338ced", "#9dc8f7"],
    },
}


def _parametros(c):
    return {
        "figure.facecolor": c["fundo"],
        "axes.facecolor": c["fundo"],
        "savefig.facecolor": c["fundo"],
        "text.color": c["texto"],
        "axes.labelcolor": c["texto2"],
        "axes.titlecolor": c["texto"],
        "xtick.color": c["texto2"],
        "ytick.color": c["texto2"],
        "axes.edgecolor": c["eixo"],
        "axes.linewidth": 0.8,
        "axes.spines.top": False,
        "axes.spines.right": False,
        "axes.grid": True,
        "axes.axisbelow": True,
        "grid.color": c["grade"],
        "grid.linewidth": 0.8,
        "grid.linestyle": "-",
        "xtick.major.size": 0,
        "ytick.major.size": 0,
        "xtick.minor.size": 0,
        "ytick.minor.size": 0,
        "xtick.major.pad": 6,
        "ytick.major.pad": 6,
        "font.family": "sans-serif",
        "font.sans-serif": ["Inter", "Segoe UI", "Helvetica", "Arial", "DejaVu Sans"],
        "mathtext.fontset": "cm",
        "font.size": 11,
        "axes.labelsize": 11,
        "legend.frameon": False,
        "legend.fontsize": 10,
        "lines.linewidth": 2,
        "lines.solid_capstyle": "round",
        "lines.solid_joinstyle": "round",
        "figure.dpi": 100,
        "savefig.dpi": 160,
        "savefig.bbox": "tight",
        "savefig.pad_inches": 0.3,
    }


def figura(nome, desenhar, tamanho=(9, 5.2)):
    """Desenha o gráfico nos dois temas, salva os PNGs e mostra a versão clara.

    `desenhar(fig, c)` recebe a figura vazia e o dicionário de cores do tema.
    """
    PASTA_FIGURAS.mkdir(exist_ok=True)
    for tema in ("escuro", "claro"):
        c = TEMAS[tema]
        with plt.rc_context(_parametros(c)):
            fig = plt.figure(figsize=tamanho)
            desenhar(fig, c)
            fig.savefig(PASTA_FIGURAS / f"{nome}-{tema}.png")
        if tema == "escuro":
            plt.close(fig)
    plt.show()


def titulo(ax, c, texto, subtitulo=None):
    """Título em negrito alinhado à esquerda, com subtítulo opcional."""
    ax.set_title(texto, loc="left", fontsize=15, fontweight="bold", color=c["texto"],
                 pad=30 if subtitulo else 12)
    if subtitulo:
        ax.annotate(subtitulo, xy=(0, 1), xycoords="axes fraction", xytext=(0, 10),
                    textcoords="offset points", ha="left", va="bottom",
                    fontsize=10.5, color=c["texto2"])


def fonte(fig, c, texto):
    """Linha de crédito dos dados, no rodapé."""
    fig.text(0.0, -0.02, texto, ha="left", va="top", fontsize=9, color=c["texto2"])


def br(x, casas=0):
    """Número no formato brasileiro: 1.234,5 (com sinal de menos tipográfico)."""
    texto = f"{x:,.{casas}f}"
    return texto.replace(",", "§").replace(".", ",").replace("§", ".").replace("-", "\u2212")


def _br_auto(valor, _posicao=None):
    if valor == 0:
        return "0"
    if abs(valor) >= 1 and float(valor).is_integer():
        return br(valor, 0)
    casas = max(1, -int(np.floor(np.log10(abs(valor)))))
    return br(valor, casas)


def eixos_br(ax, x=True, y=True):
    """Rótulos dos eixos com vírgula decimal e ponto de milhar."""
    if x:
        ax.xaxis.set_major_formatter(FuncFormatter(_br_auto))
    if y:
        ax.yaxis.set_major_formatter(FuncFormatter(_br_auto))
