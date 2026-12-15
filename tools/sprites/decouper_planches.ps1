<#
.SYNOPSIS
  Découpe une planche de sprites en PNG transparents nommés pour Unity.

.DESCRIPTION
  Lit le manifeste planches.json, découpe la planche indiquée selon sa grille,
  retire le fond magenta, recadre chaque sprite et l'écrit dans :
  Assets/Art/Resources/Sprites/<dossier>/<nom>.png

  Propriétés facultatives d'un item de planches.json :
    stretch : true  -> le contenu est étiré sur toute la case (tuiles de terrain sans marge)
    clip    : "nom" -> les cases de même clip (cadres d'une animation) partagent le même recadrage

  Compatible Windows PowerShell 5.1. Aucune opération réseau, aucun accès Git.

.EXAMPLE
  .\decouper_planches.ps1 -Planche .\planche_S01.png -Id S01

.EXAMPLE
  .\decouper_planches.ps1 -Planche C:\Images\planche_S01.png -Id S01 -Tolerance 130
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$Planche,

    [Parameter(Mandatory = $true)]
    [string]$Id,

    [ValidateRange(0, 441)]
    [int]$Tolerance = 110,

    [string]$Manifeste = "",

    [string]$Sortie = ""
)

$ErrorActionPreference = "Stop"

# ---------------------------------------------------------------------------
# Chemins
# ---------------------------------------------------------------------------

$racineProjet = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

if ([string]::IsNullOrWhiteSpace($Manifeste)) {
    $Manifeste = Join-Path $PSScriptRoot "planches.json"
}

if ([string]::IsNullOrWhiteSpace($Sortie)) {
    $Sortie = Join-Path $racineProjet "Assets\Art\Resources\Sprites"
}

if ([string]::IsNullOrWhiteSpace($Planche)) {
    throw "Le paramètre -Planche est vide."
}

try {
    $cheminPlanche = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Planche)
    $cheminManifeste = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Manifeste)
    $cheminSortie = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Sortie)
}
catch {
    throw "Impossible de résoudre un des chemins fournis. Détail : $($_.Exception.Message)"
}

if (-not [System.IO.File]::Exists($cheminPlanche)) {
    throw "Planche introuvable : $cheminPlanche"
}

if (-not [System.IO.File]::Exists($cheminManifeste)) {
    throw "Manifeste introuvable : $cheminManifeste"
}

# ---------------------------------------------------------------------------
# Code C# : traitement des pixels
# ---------------------------------------------------------------------------

if (-not ("SpriteCutter" -as [type])) {
    Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

public static class SpriteCutter
{
    // Charge une image depuis son chemin et en crée une copie indépendante.
    // Le fichier source peut ainsi être refermé immédiatement.
    public static Bitmap LoadBitmap(string path)
    {
        using (Image original = Image.FromFile(path))
        {
            return new Bitmap(original);
        }
    }

    // Retourne le sprite de la case : fond retiré, recadré et redimensionné.
    public static Bitmap Cut(
        Bitmap src,
        int cx, int cy, int cw, int ch,
        int w, int h,
        bool stretch,
        int tol,
        int kr, int kg, int kb,
        int[] forced)
    {
        if (cw <= 0 || ch <= 0 || w <= 0 || h <= 0)
            throw new ArgumentException("Dimensions de case ou de sortie invalides.");

        Bitmap cell = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);

        using (Graphics g = Graphics.FromImage(cell))
        {
            g.DrawImage(
                src,
                new Rectangle(0, 0, cw, ch),
                new Rectangle(cx, cy, cw, ch),
                GraphicsUnit.Pixel
            );
        }

        Rectangle all = new Rectangle(0, 0, cw, ch);
        BitmapData d = cell.LockBits(
            all,
            ImageLockMode.ReadWrite,
            PixelFormat.Format32bppArgb
        );

        // Ces variables doivent être déclarées hors du bloc try :
        // elles sont utilisées ensuite pour calculer le rectangle recadré.
        int minX = cw, minY = ch, maxX = -1, maxY = -1;

        try
        {
            int stride = d.Stride;
            byte[] px = new byte[Math.Abs(stride) * ch];
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);

            double soft = 45.0;

            for (int y = 0; y < ch; y++)
            {
                for (int x = 0; x < cw; x++)
                {
                    int i = y * stride + x * 4;

                    int b = px[i];
                    int gg = px[i + 1];
                    int r = px[i + 2];

                    double dr = r - kr;
                    double dg = gg - kg;
                    double db = b - kb;
                    double dist = Math.Sqrt(dr * dr + dg * dg + db * db);

                    int a;
                    if (tol < 0)
                        a = 255; // planche sans fond à retirer (ex. fond plein écran)
                    else if (dist <= tol)
                        a = 0;
                    else if (dist >= tol + soft)
                        a = 255;
                    else
                        a = (int)(255.0 * (dist - tol) / soft);

                    px[i + 3] = (byte)a;

                    if (a > 24)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length);
        }
        finally
        {
            cell.UnlockBits(d);
        }

        // Animation : tous les cadres d'un même "clip" partagent le même rectangle de recadrage
        // (calculé par Bounds), pour conserver échelle et point d'ancrage d'un cadre à l'autre.
        if (forced != null)
        {
            minX = forced[0];
            minY = forced[1];
            maxX = forced[2];
            maxY = forced[3];
        }

        if (maxX < minX || maxY < minY)
        {
            cell.Dispose();
            return null;
        }

        int bw = maxX - minX + 1;
        int bh = maxY - minY + 1;

        Bitmap outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);

        try
        {
            using (Graphics g2 = Graphics.FromImage(outBmp))
            {
                g2.Clear(Color.Transparent);
                g2.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g2.SmoothingMode = SmoothingMode.HighQuality;
                g2.PixelOffsetMode = PixelOffsetMode.HighQuality;

                Rectangle srcRect = new Rectangle(minX, minY, bw, bh);

                if (stretch)
                {
                    g2.DrawImage(
                        cell,
                        new Rectangle(0, 0, w, h),
                        srcRect,
                        GraphicsUnit.Pixel
                    );
                }
                else
                {
                    double box = Math.Min(w, h) * 0.84;
                    double scale = Math.Min(box / bw, box / bh);

                    int dw = Math.Max(1, (int)Math.Round(bw * scale));
                    int dh = Math.Max(1, (int)Math.Round(bh * scale));

                    int dx = (w - dw) / 2;
                    int dy = (h - dh) / 2;

                    g2.DrawImage(
                        cell,
                        new Rectangle(dx, dy, dw, dh),
                        srcRect,
                        GraphicsUnit.Pixel
                    );
                }
            }

            return outBmp;
        }
        catch
        {
            outBmp.Dispose();
            throw;
        }
        finally
        {
            cell.Dispose();
        }
    }

    // Rectangle englobant (minX, minY, maxX, maxY) des pixels visibles d'une case, ou null si elle est vide.
    public static int[] Bounds(
        Bitmap src,
        int cx, int cy, int cw, int ch,
        int tol,
        int kr, int kg, int kb)
    {
        double soft = 45.0;
        int minX = cw, minY = ch, maxX = -1, maxY = -1;

        for (int y = 0; y < ch; y++)
        {
            for (int x = 0; x < cw; x++)
            {
                Color p = src.GetPixel(cx + x, cy + y);
                double dr = p.R - kr;
                double dg = p.G - kg;
                double db = p.B - kb;
                double dist = Math.Sqrt(dr * dr + dg * dg + db * db);

                double a;
                if (tol < 0) a = 255;
                else if (dist <= tol) a = 0;
                else if (dist >= tol + soft) a = 255;
                else a = 255.0 * (dist - tol) / soft;

                if (a > 24)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }

        if (maxX < minX || maxY < minY) return null;
        return new int[] { minX, minY, maxX, maxY };
    }

    // Estime la couleur du fond avec la moyenne des quatre coins (carrés de 8 px).
    public static int[] Background(Bitmap src)
    {
        int n = Math.Min(8, Math.Min(src.Width, src.Height));

        if (n <= 0)
            throw new ArgumentException("L'image source est vide.");

        long r = 0, g = 0, b = 0;
        int count = 0;

        int[] xs = { 0, src.Width - n };
        int[] ys = { 0, src.Height - n };

        foreach (int x0 in xs)
        {
            foreach (int y0 in ys)
            {
                for (int y = y0; y < y0 + n; y++)
                {
                    for (int x = x0; x < x0 + n; x++)
                    {
                        Color p = src.GetPixel(x, y);
                        r += p.R;
                        g += p.G;
                        b += p.B;
                        count++;
                    }
                }
            }
        }

        return new int[]
        {
            (int)(r / count),
            (int)(g / count),
            (int)(b / count)
        };
    }
}
"@
}

# ---------------------------------------------------------------------------
# Lecture du manifeste
# ---------------------------------------------------------------------------

$json = Get-Content -LiteralPath $cheminManifeste -Raw -Encoding UTF8 | ConvertFrom-Json

# IMPORTANT : ne pas appeler cette variable $planche.
# PowerShell ne distingue pas $Planche de $planche (casse ignorée).
$fichePlanche = $json.sheets |
    Where-Object { [string]$_.id -eq $Id } |
    Select-Object -First 1

if ($null -eq $fichePlanche) {
    $idsDisponibles = ($json.sheets | ForEach-Object { [string]$_.id }) -join ", "
    throw "Planche inconnue dans le manifeste : $Id. Identifiants disponibles : $idsDisponibles"
}

$cols = [int]$fichePlanche.cols
$rows = [int]$fichePlanche.rows

if ($cols -le 0 -or $rows -le 0) {
    throw "Grille invalide dans le manifeste pour $Id : $cols colonnes x $rows lignes."
}

# ---------------------------------------------------------------------------
# Chargement et découpage
# ---------------------------------------------------------------------------

Add-Type -AssemblyName System.Drawing

Write-Host "Chargement de : $cheminPlanche"

$src = [SpriteCutter]::LoadBitmap($cheminPlanche)

try {
    $cw = [int][math]::Floor($src.Width / $cols)
    $ch = [int][math]::Floor($src.Height / $rows)

    if ($cw -le 0 -or $ch -le 0) {
        throw "La planche est trop petite pour la grille $cols x $rows."
    }

    $fond = [SpriteCutter]::Background($src)

    Write-Host (
        "Planche {0} : {1} x {2} px, cases {3} x {4}, fond estimé RGB({5},{6},{7}), tolérance {8}" -f
        $Id, $src.Width, $src.Height, $cw, $ch,
        $fond[0], $fond[1], $fond[2], $Tolerance
    )

    $sansFond = ($null -ne $fichePlanche.nokey) -and [bool]$fichePlanche.nokey
    $toleranceEffective = $Tolerance
    if ($sansFond) { $toleranceEffective = -1 }

    if (
        (-not $sansFond) -and (
        [math]::Abs($fond[0] - 255) -gt 70 -or
        $fond[1] -gt 90 -or
        [math]::Abs($fond[2] - 255) -gt 70 )
    ) {
        Write-Warning "Le fond ne ressemble pas à du magenta uni (#FF00FF). Le découpage peut être imprécis."
    }

    $ecrits = 0
    $items = @($fichePlanche.items)

    # Animations : les cases partageant la même propriété "clip" sont recadrées avec UN SEUL rectangle
    # (union des rectangles visibles), donc même échelle et même ancrage sur tous les cadres.
    $unions = @{}
    for ($j = 0; $j -lt $items.Count; $j++) {
        $it = $items[$j]
        if ([string]::IsNullOrWhiteSpace([string]$it.file)) { continue }
        if ([string]::IsNullOrWhiteSpace([string]$it.clip)) { continue }
        $cj = $j % $cols
        $lj = [int][math]::Floor($j / $cols)
        if ($lj -ge $rows) { continue }
        $b = [SpriteCutter]::Bounds($src, ($cj * $cw), ($lj * $ch), $cw, $ch, $toleranceEffective, $fond[0], $fond[1], $fond[2])
        if ($null -eq $b) { continue }
        $k = [string]$it.clip
        if (-not $unions.ContainsKey($k)) {
            $unions[$k] = @($b[0], $b[1], $b[2], $b[3])
        }
        else {
            $u = $unions[$k]
            $unions[$k] = @(
                [math]::Min($u[0], $b[0]), [math]::Min($u[1], $b[1]),
                [math]::Max($u[2], $b[2]), [math]::Max($u[3], $b[3])
            )
        }
    }

    for ($i = 0; $i -lt $items.Count; $i++) {
        $item = $items[$i]

        if ([string]::IsNullOrWhiteSpace([string]$item.file)) {
            continue
        }

        $col = $i % $cols
        $lig = [int][math]::Floor($i / $cols)

        if ($lig -ge $rows) {
            Write-Warning ("Case {0} ({1}) : hors de la grille, ignorée." -f ($i + 1), $item.file)
            continue
        }

        $largeurSortie = [int]$item.w
        $hauteurSortie = [int]$item.h

        if ($largeurSortie -le 0 -or $hauteurSortie -le 0) {
            Write-Warning ("Case {0} ({1}) : dimensions de sortie invalides, ignorée." -f ($i + 1), $item.file)
            continue
        }

        $forced = $null
        if ((-not [string]::IsNullOrWhiteSpace([string]$item.clip)) -and $unions.ContainsKey([string]$item.clip)) {
            $forced = [int[]]$unions[[string]$item.clip]
        }

        $bmp = [SpriteCutter]::Cut(
            $src,
            ($col * $cw),
            ($lig * $ch),
            $cw,
            $ch,
            $largeurSortie,
            $hauteurSortie,
            [bool]$item.stretch,
            $toleranceEffective,
            $fond[0],
            $fond[1],
            $fond[2],
            $forced
        )

        if ($null -eq $bmp) {
            Write-Warning ("Case {0} ({1}) : vide, rien écrit." -f ($i + 1), $item.file)
            continue
        }

        try {
            $dossierSortie = Join-Path $cheminSortie ([string]$item.dir)
            New-Item -ItemType Directory -Force -Path $dossierSortie | Out-Null

            $fichierSortie = Join-Path $dossierSortie ([string]$item.file + ".png")
            $bmp.Save($fichierSortie, [System.Drawing.Imaging.ImageFormat]::Png)

            $ecrits++
            Write-Host ("  OK  {0}  ->  {1}" -f $item.file, $fichierSortie)
        }
        finally {
            $bmp.Dispose()
        }
    }

    Write-Host ("Terminé : {0} sprite(s) écrit(s) dans {1}" -f $ecrits, $cheminSortie)
}
finally {
    $src.Dispose()
}
