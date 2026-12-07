$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Add-Type -Path (Join-Path $root 'Assets\Scripts\FiveGameBatchModels.cs')
$script:checks = 0
function Check([bool]$ok,[string]$message){$script:checks++;if(-not $ok){throw $message}}
$soccer = New-Object PocketArcade.SoccerPoolBoard 2
Check ($soccer.Shoot(1,500,0)) 'Soccer Pool accepts a legal shot'; Check ($soccer.Shots -eq 1) 'Soccer Pool records turns'
Check (([PocketArcade.SoccerPoolBoard]::FromSave($soccer.Save())).Shots -eq 1) 'Soccer Pool save round-trip'
$archery = New-Object PocketArcade.ArcheryBoard 2
$archery.Aim(5,-5); Check ($archery.Shoot()) 'Archery releases an arrow'; Check (($archery.You -ge 0) -and ($archery.Cpu -ge 0)) 'Archery scores competitors'
for($i=0;$i -lt 8;$i++){$null=$archery.Shoot()}; Check $archery.Complete 'Archery completes after nine arrows'
$words = New-Object PocketArcade.WordFinderBoard 0,0
foreach($c in 'CAT'.ToCharArray()){$null=$words.Add($c)}; Check ($words.Submit()) 'Word Finder accepts a listed word'; Check ($words.Found.Count -eq 1) 'Word Finder tracks finds'
Check (([PocketArcade.WordFinderBoard]::FromSave($words.Save())).Found.Count -eq 1) 'Word Finder save round-trip'
$fruit = New-Object PocketArcade.FruitMergeBoard 0
Check ($fruit.Drop(0)) 'Fruit Merge first drop'; Check ($fruit.Drop(1)) 'Fruit Merge second drop'; Check ($fruit.Score -gt 0) 'Equal fruit merge and score'
Check (([PocketArcade.FruitMergeBoard]::FromSave($fruit.Save())).Score -eq $fruit.Score) 'Fruit Merge save round-trip'
$flappy=New-Object PocketArcade.FlappyJumpBoard 1
Check ($flappy.Tap()) 'Flappy Jump jump input'; Check ($flappy.Step()) 'Flappy Jump advances physics'; Check ($flappy.Y -ne 500) 'Flappy Jump changes height'
Check (([PocketArcade.FlappyJumpBoard]::FromSave($flappy.Save())).Y -eq $flappy.Y) 'Flappy Jump save round-trip'
Write-Output ("PASS: FiveGameBatchModels " + $script:checks + " assertions")
