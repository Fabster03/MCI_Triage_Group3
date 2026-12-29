# Generates placeholder voice lines for the conscious patients with the offline Windows
# text-to-speech voice "Microsoft Zira" (en-US). Output:
#   Assets/MciTriage/Audio/Resources/MciTriageVoices/<PatientId>/<PatientId>_<nn>.wav
#
# These are placeholders. Better: record the lines yourselves (phone is fine, mono WAV),
# name them the same way and overwrite the files - PatientAudio loads whatever is in the folder.
#
# Windows only ships female voices here, so the male patients are lowered by playing the
# audio more slowly (sample-rate header trick, about -16 % pitch and tempo).
#
# Run from the repo root:  powershell -ExecutionPolicy Bypass -File Tools/generate_voice_placeholders.ps1

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Speech

$root = Join-Path $PSScriptRoot "..\Assets\MciTriage\Audio\Resources\MciTriageVoices"

# Only conscious patients speak (P04 and P05 are unresponsive).
$patients = @(
    @{ Id = "P01"; Male = $true;  Rate = 2;  Lines = @(
        "Hey! Over here! What happened? People are hurt!",
        "I'm okay, I'm okay. Help the others, please!",
        "Is anyone in charge here? I need to call my wife!") },
    @{ Id = "P02"; Male = $false; Rate = 0;  Lines = @(
        "Help! Please, my leg!",
        "It hurts so much.",
        "Please, don't leave me here!",
        "I can't stand up.") },
    @{ Id = "P03"; Male = $true;  Rate = -3; Lines = @(
        "Help... please.",
        "I... can't... breathe.",
        "My chest... it hurts.") }
)

$synth = New-Object System.Speech.Synthesis.SpeechSynthesizer
$synth.SelectVoice("Microsoft Zira Desktop")
$format = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050,
    [System.Speech.AudioFormat.AudioBitsPerSample]::Sixteen, [System.Speech.AudioFormat.AudioChannel]::Mono)

foreach ($p in $patients) {
    $dir = Join-Path $root $p.Id
    New-Item -ItemType Directory -Force $dir | Out-Null
    $pitch = if ($p.Male) { "x-low" } else { "medium" }
    $synth.Rate = $p.Rate
    for ($i = 0; $i -lt $p.Lines.Count; $i++) {
        $file = Join-Path $dir ("{0}_{1:00}.wav" -f $p.Id, ($i + 1))
        $text = [System.Security.SecurityElement]::Escape($p.Lines[$i])
        $ssml = "<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='en-US'>" +
                "<prosody pitch='$pitch'>$text</prosody></speak>"
        $synth.SetOutputToWaveFile($file, $format)
        $synth.SpeakSsml($ssml)
        $synth.SetOutputToNull()

        if ($p.Male) {
            # Rewrite the WAV header: same samples, lower sample rate -> deeper and slower.
            $bytes = [System.IO.File]::ReadAllBytes($file)
            $rate = 18500
            [BitConverter]::GetBytes([int]$rate).CopyTo($bytes, 24)       # sample rate
            [BitConverter]::GetBytes([int]($rate * 2)).CopyTo($bytes, 28) # byte rate (16 bit mono)
            [System.IO.File]::WriteAllBytes($file, $bytes)
        }
        Write-Host "wrote $file"
    }
}
$synth.Dispose()
