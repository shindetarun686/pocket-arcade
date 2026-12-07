$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Add-Type -Path (Join-Path $root 'Assets\Scripts\FinalFiveModels.cs')
$script:checks=0
function Check([bool]$ok,[string]$message){$script:checks++;if(-not $ok){throw $message}}
$sea=New-Object PocketArcade.SeaBattleBoard 2
Check ($sea.Fire(0)) 'Sea Battle accepts a fresh target'; Check ($sea.Shots -eq 1) 'Sea Battle records shots'; Check ($sea.CpuFired -contains $true) 'Sea Battle bot returns fire'
Check (([PocketArcade.SeaBattleBoard]::FromSave($sea.Save())).Shots -eq 1) 'Sea Battle save round-trip'
$sand=New-Object PocketArcade.SandFallBoard 1
Check ($sand.Drop(0)) 'Sand Fall accepts drop'; Check ($sand.Cells[72] -ne 0) 'Sand Fall gravity settles grain'; Check (([PocketArcade.SandFallBoard]::FromSave($sand.Save())).Moves -eq 1) 'Sand Fall save round-trip'
$animals=New-Object PocketArcade.AnimalStackBoard 1
$animals.Move(-8);$animals.Rotate();Check ($animals.Drop()) 'Animal Stack drops player and bot animals';Check ($animals.Xs.Count -ge 1) 'Animal Stack records stack';Check (([PocketArcade.AnimalStackBoard]::FromSave($animals.Save())).Xs.Count -eq $animals.Xs.Count) 'Animal Stack save round-trip'
$snakes=New-Object PocketArcade.SnakesArenaBoard 1
Check ($snakes.Step()) 'Snakes arena advances';Check ($snakes.Steps -eq 1) 'Snakes arena counts step';Check (([PocketArcade.SnakesArenaBoard]::FromSave($snakes.Save())).Body.Count -eq $snakes.Body.Count) 'Snakes arena save round-trip'
$guess=New-Object PocketArcade.GuessPersonBoard 1
Check ($guess.Ask(0)) 'Guess Person asks trait';$active=($guess.Active|Where-Object {$_}).Count;Check ($active -lt 12) 'Guess Person filters roster';Check ($guess.Guess($guess.Target)) 'Guess Person accepts candidate';Check $guess.Won 'Guess Person identifies target';Check (([PocketArcade.GuessPersonBoard]::FromSave($guess.Save())).Won) 'Guess Person save round-trip'
Write-Output ("PASS: FinalFiveModels " + $script:checks + " assertions")
