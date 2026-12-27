<#
Temporary spoken lines, made with the speech program that is part of Windows. Written straight into files:
nothing is ever played through the speakers. They sound like a machine and must NOT be in a public build.

  pwsh tools/voices.ps1                make the files that are missing or whose text changed
  pwsh tools/voices.ps1 -Force         make all temporary files again
  pwsh tools/voices.ps1 -List          show the lines and the state of their files
  pwsh tools/voices.ps1 -CheckPublic   exit 1 if temporary voices are in the project or in build/
  pwsh tools/voices.ps1 -Remove        delete the temporary files (and only those)

Files: game/Assets/Game/Audio/Resources/Voice/<line id>.wav, with the mark CM-TEMP-VOICE inside.
A file without the mark is a real recording: this tool never changes or deletes it.
Lines: CM.Core.StoryText, and the lines of CM.Core.CampaignText that Ysmere speaks (c.*). Run it again after the story lines change. Unity imports the files at its next start.
#>
param([switch]$Force, [switch]$List, [switch]$CheckPublic, [switch]$Remove)
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$folder = Join-Path $root 'game/Assets/Game/Audio/Resources/Voice'
$buildNote = Join-Path $root 'build/DO_NOT_PUBLISH_temporary_voices.txt'
$mark = 'CM-TEMP-VOICE'

function Test-Temp([string]$File) {
    [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($File)).Contains($mark)
}
function Get-TempFiles {
    if (-not (Test-Path $folder)) { return @() }
    @(Get-ChildItem $folder -Filter *.wav -File | Where-Object { Test-Temp $_.FullName })
}

if ($CheckPublic) {
    $temp = @(Get-TempFiles)
    $bad = $false
    if ($temp.Count) { Write-Host "FAIL $($temp.Count) temporary voice files are in $folder"; $bad = $true }
    if (Test-Path $buildNote) { Write-Host "FAIL the build in build/ holds temporary voices"; $bad = $true }
    if ($bad) { exit 1 }
    Write-Host 'OK   no temporary voices'; exit 0
}

if ($Remove) {
    $temp = @(Get-TempFiles)
    foreach ($f in $temp) {
        Remove-Item $f.FullName
        if (Test-Path "$($f.FullName).meta") { Remove-Item "$($f.FullName).meta" }
    }
    Write-Host "removed $($temp.Count) temporary voice files"; exit 0
}

# The lines, exactly as the game shows them. The owner's words are never corrected.
$core = Join-Path $root 'game/Assets/Game/Core/Story'
Add-Type -Path (Join-Path $core 'StoryText.cs')
$lines = [CM.Core.StoryText]::AllIds | ForEach-Object { [pscustomobject]@{ Id = $_; Text = [CM.Core.StoryText]::Get($_) } }
Add-Type -Path (Join-Path $core 'CampaignText.cs')
$lines = @($lines) + @([CM.Core.CampaignText]::AllIds | Where-Object { $_ -like 'c.*' } | ForEach-Object { [pscustomobject]@{ Id = $_; Text = [CM.Core.CampaignText]::Find($_) } })

# The caption keeps the spelling of the owner. The voice says the normal words.
function Get-Spoken([string]$Text) { $Text -creplace '\bu\b', 'you' -creplace '\blvl\b', 'level' -creplace '\bIm\b', "I'm" -creplace '\bdont\b', "don't" }

# Who speaks. Lines with another beginning (letters.3, screen.*, r.*) are only shown.
# Effect System: the voice of the game itself. It must sound like neither the hero nor Ysmere: lower than her, even, from a large empty place.
function Get-Speaker([string]$Id) {
    if ($Id -like 'n.*') { return @{ Voice = 'Microsoft David Desktop'; Rate = -1 } }
    if ($Id -like 'thought.*') { return @{ Voice = 'Microsoft David Desktop'; Rate = -2 } }
    if ($Id -like 'g.*' -or $Id -like 'goddess.*' -or $Id -like 'c.*') { return @{ Voice = 'Microsoft Zira Desktop'; Rate = -2 } }
    if ($Id -in 'letters.1', 'letters.2') { return @{ Voice = 'Microsoft Zira Desktop'; Rate = 0; Effect = 'System' } }
    $null
}

function Get-Stamp($Line, $Speaker) {
    $sha = [Security.Cryptography.SHA256]::Create()
    $effect = if ($Speaker.Effect) { "|$($Speaker.Effect)" } else { '' }
    $bytes = [Text.Encoding]::UTF8.GetBytes("$($Speaker.Voice)|$($Speaker.Rate)|$(Get-Spoken $Line.Text)$effect")
    "$mark " + ([BitConverter]::ToString($sha.ComputeHash($bytes)) -replace '-', '').Substring(0, 16)
}

function Get-State($File, $Stamp) {
    if (-not (Test-Path $File)) { return 'missing' }
    $text = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($File))
    if (-not $text.Contains($mark)) { return 'real' }
    if ($text.Contains($Stamp)) { 'current' } else { 'old' }
}

if ($List) {
    foreach ($line in $lines) {
        $who = Get-Speaker $line.Id
        $state = if ($who) { Get-State (Join-Path $folder "$($line.Id).wav") (Get-Stamp $line $who) } else { 'not spoken' }
        '{0,-16} {1,-11} {2}' -f $line.Id, $state, $line.Text
    }
    exit 0
}

# Cuts the silence at both ends, sets the loudness and writes the file with the mark.
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Text;
public static class VoiceFile
{
    // Played 17 % slower and lower, then the same voice three times close together (a hollow, even sound) and a long soft echo.
    static short[] System_(short[] a, int rate)
    {
        const double Slow = 0.83;
        int n = (int)(a.Length / Slow), tail = (int)(rate * 0.55);
        var x = new double[n + tail];
        for (int i = 0; i < n; i++)
        {
            double at = i * Slow; int k = (int)at;
            if (k + 1 < a.Length) x[i] = a[k] + (a[k + 1] - a[k]) * (at - k);
        }
        var y = new double[x.Length];
        int d1 = rate * 9 / 1000, d2 = rate * 17 / 1000, e1 = rate * 140 / 1000, e2 = rate * 230 / 1000;
        double low = 0;
        for (int i = 0; i < y.Length; i++)
        {
            double v = x[i] + (i >= d1 ? 0.55 * x[i - d1] : 0) + (i >= d2 ? 0.40 * x[i - d2] : 0);
            double back = (i >= e1 ? 0.30 * y[i - e1] : 0) + (i >= e2 ? 0.22 * y[i - e2] : 0);
            low += (back - low) * 0.35;
            y[i] = v + low;
        }
        double top = 1;
        foreach (double v in y) top = Math.Max(top, Math.Abs(v));
        var result = new short[y.Length];
        for (int i = 0; i < y.Length; i++) result[i] = (short)(y[i] / top * 30000);
        return result;
    }

    public static double Finish(byte[] wav, string file, string stamp, bool system)
    {
        int at = 12, start = -1, length = 0, rate = 0;
        while (at + 8 <= wav.Length)
        {
            string id = Encoding.ASCII.GetString(wav, at, 4);
            int size = BitConverter.ToInt32(wav, at + 4);
            if (id == "fmt ") rate = BitConverter.ToInt32(wav, at + 12);
            if (id == "data") { start = at + 8; length = Math.Min(size, wav.Length - start); }
            at += 8 + size + (size & 1);
        }
        if (start < 0 || rate == 0) throw new Exception("no sound data");
        var s = new short[length / 2];
        Buffer.BlockCopy(wav, start, s, 0, s.Length * 2);
        if (system) s = System_(s, rate);
        int first = 0, last = s.Length - 1, peak = 1;
        while (first < s.Length && Math.Abs((int)s[first]) < 250) first++;
        while (last > first && Math.Abs((int)s[last]) < 250) last--;
        if (first >= last) throw new Exception("the speech program wrote only silence");
        first = Math.Max(0, first - rate / 30);
        last = Math.Min(s.Length - 1, last + rate / 8);
        for (int i = first; i <= last; i++) peak = Math.Max(peak, Math.Abs((int)s[i]));
        double gain = 0.7 * 32767 / peak;
        int n = last - first + 1;
        byte[] note = Encoding.ASCII.GetBytes(stamp + "\0");
        if ((note.Length & 1) == 1) Array.Resize(ref note, note.Length + 1);
        using (var w = new BinaryWriter(File.Create(file)))
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(4 + 24 + 8 + n * 2 + 8 + 4 + 8 + note.Length);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(n * 2);
            for (int i = first; i <= last; i++) w.Write((short)Math.Round(s[i] * gain));
            w.Write(Encoding.ASCII.GetBytes("LIST"));
            w.Write(4 + 8 + note.Length);
            w.Write(Encoding.ASCII.GetBytes("INFOICMT"));
            w.Write(note.Length);
            w.Write(note);
        }
        return n / (double)rate;
    }
}
'@

Add-Type -AssemblyName System.Speech
$speech = New-Object System.Speech.Synthesis.SpeechSynthesizer
$speech.SetOutputToNull()      # first of all: from here on nothing can reach the speakers
$installed = @($speech.GetInstalledVoices() | ForEach-Object { $_.VoiceInfo.Name })
$format = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050, [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)
New-Item -ItemType Directory -Force $folder | Out-Null

$made = 0; $kept = 0; $real = 0; $total = 0.0
try {
    foreach ($line in $lines) {
        $who = Get-Speaker $line.Id
        if (-not $who) { continue }
        $file = Join-Path $folder "$($line.Id).wav"
        $stamp = Get-Stamp $line $who
        $state = Get-State $file $stamp
        if ($state -eq 'real') { $real++; continue }
        if ($state -eq 'current' -and -not $Force) { $kept++; continue }
        if ($installed -notcontains $who.Voice) { throw "The Windows voice '$($who.Voice)' is not installed." }

        $memory = New-Object IO.MemoryStream
        $speech.SelectVoice($who.Voice)
        $speech.Rate = $who.Rate
        $speech.SetOutputToAudioStream($memory, $format)
        $speech.Speak((Get-Spoken $line.Text))
        $speech.SetOutputToNull()
        # SetOutputToAudioStream writes raw samples: give them a header for VoiceFile
        $raw = $memory.ToArray()
        $wav = New-Object IO.MemoryStream
        $w = New-Object IO.BinaryWriter($wav)
        $w.Write([Text.Encoding]::ASCII.GetBytes('RIFF')); $w.Write([int](36 + $raw.Length))
        $w.Write([Text.Encoding]::ASCII.GetBytes('WAVEfmt ')); $w.Write([int]16); $w.Write([int16]1); $w.Write([int16]1)
        $w.Write([int]22050); $w.Write([int]44100); $w.Write([int16]2); $w.Write([int16]16)
        $w.Write([Text.Encoding]::ASCII.GetBytes('data')); $w.Write([int]$raw.Length); $w.Write($raw); $w.Flush()
        $seconds = [VoiceFile]::Finish($wav.ToArray(), $file, $stamp, $who.Effect -eq 'System')
        $total += $seconds
        $made++
        '{0,-16} {1,5:0.00} s  {2}' -f $line.Id, $seconds, $line.Text
    }
} finally {
    $speech.SetOutputToNull()
    $speech.Dispose()
}

# temporary files of lines that no longer exist
$spoken = @($lines | Where-Object { Get-Speaker $_.Id } | ForEach-Object { "$($_.Id).wav" })
foreach ($f in @(Get-TempFiles | Where-Object { $spoken -notcontains $_.Name })) {
    Remove-Item $f.FullName
    if (Test-Path "$($f.FullName).meta") { Remove-Item "$($f.FullName).meta" }
    "removed $($f.Name): its line is gone"
}
Write-Host ("OK   {0} made ({1:0.0} s), {2} unchanged, {3} real recordings left alone. Temporary: not for a public build." -f $made, $total, $kept, $real)
