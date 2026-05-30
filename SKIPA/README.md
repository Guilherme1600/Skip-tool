# SKIPA Mod — Setup Guide

## Estrutura de Pastas

```
SKIPA/
├── About/
│   └── About.xml
├── Assemblies/
│   └── SKIPA.dll          ← gerado ao compilar
├── Defs/
│   └── TabButtonDefs/
│       └── SKIPA_MainTab.xml
├── Languages/
│   └── English/
│       └── Keyed/
│           └── SKIPA_Keys.xml
├── Source/
│   └── SKIPA/
│       ├── SKIPAMod.cs
│       └── SKIPA.csproj
└── Textures/
    └── UI/
        └── SKIPA/
            ├── SKIPA_Skip.png       ← skip.png (ícone da aba)
            ├── SKIPA_1D.png         ← 1d.png
            ├── SKIPA_Week.png       ← week.png
            ├── SKIPA_Month.png      ← month.png
            ├── SKIPA_1Y.png         ← 1y.png
            ├── SKIPA_10Y.png        ← 10y.png
            └── SKIPA_Immigrant.png  ← imigrante.png
```

---

## 📁 Onde colocar cada imagem PNG

| Ficheiro original | Renomear para | Pasta destino |
|---|---|---|
| `skip.png` | `SKIPA_Skip.png` | `Textures/UI/SKIPA/` |
| `1d.png` | `SKIPA_1D.png` | `Textures/UI/SKIPA/` |
| `week.png` | `SKIPA_Week.png` | `Textures/UI/SKIPA/` |
| `month.png` | `SKIPA_Month.png` | `Textures/UI/SKIPA/` |
| `1y.png` | `SKIPA_1Y.png` | `Textures/UI/SKIPA/` |
| `10y.png` | `SKIPA_10Y.png` | `Textures/UI/SKIPA/` |
| `imigrante.png` | `SKIPA_Immigrant.png` | `Textures/UI/SKIPA/` |

> **Nota:** Os nomes são case-sensitive no Linux/macOS. No Windows podes usar maiúsculas/minúsculas livremente.

---

## ⚙️ Como compilar

### Pré-requisitos
- .NET SDK 4.7.2 ou superior (ou Visual Studio / Rider)
- RimWorld instalado

### Passos
1. Abre `Source/SKIPA/SKIPA.csproj` no Visual Studio ou Rider.
2. Define a variável de ambiente `RIMWORLD_PATH` apontando para a tua pasta do RimWorld.  
   Exemplo Windows: `C:\Program Files (x86)\Steam\steamapps\common\RimWorld`
3. Compila o projeto (Build → Build Solution).
4. O ficheiro `SKIPA.dll` será colocado automaticamente em `Assemblies/`.

---

## 🎮 Tempos de Skip

| Botão | Tempo RimWorld |
|---|---|
| 1D | 1 dia (60.000 ticks) |
| Week | 5 dias (semana RimWorld — 1 mês = 15 dias → 1 semana ≈ 5 dias) |
| Month | 15 dias |
| 1Y | 60 dias (4 meses × 15 dias) |
| 10Y | 600 dias |

---

## 🧬 Modos de Xenotype (Imigrantes)

| Modo | Comportamento |
|---|---|
| **Colony** | Usa o xenotype mais comum entre os teus colonos |
| **Random** | Escolhe aleatoriamente de todos os xenotypes disponíveis |
| **Custom** | Tu seleccionas quais xenotypes podem aparecer (lista com checkboxes) |

O número de imigrantes é um campo de texto livre — podes escrever qualquer valor (ex: `5`, `100`, `999999`).  
Valores acima de 500 mostram um aviso de confirmação para evitar lag acidental.

---

## 📦 Instalação manual (sem Steam Workshop)

1. Copia a pasta `SKIPA/` inteira para:  
   `...\RimWorld\Mods\SKIPA\`
2. Ativa o mod no launcher do RimWorld.
3. Confirma que o `SKIPA.dll` está em `Assemblies/`.

---

## 🔧 Notas de desenvolvimento

- O código usa `Find.TickManager.DebugSetTicksGame()` para o skip de tempo (mesmo mecanismo do modo dev do RimWorld).
- Os imigrantes são gerados com `PawnGenerator.GeneratePawn()` com a faction do jogador.
- A aba usa `MainButtonDef` com `tabWindowClass` apontando para `SKIPA.MainTabWindow_SKIPA`.
- Se uma textura não for encontrada, o botão faz fallback para texto simples (não crasha).
