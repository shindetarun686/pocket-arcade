$ErrorActionPreference = 'Stop'
Add-Type -Path (Join-Path $PSScriptRoot '..\Assets\Scripts\WordGameModels.cs')
$script:assertions = 0
function Assert-Word($condition, $message) { $script:assertions++; if (-not $condition) { throw $message } }
function Assert-Rejected([scriptblock]$operation, $message) {
    $rejected=$false; try { & $operation } catch { $rejected=$true }; Assert-Word $rejected $message
}
$vocabulary=[PocketArcade.ArcadeWords]::FiveLetters
Assert-Word ($vocabulary.Count -gt 200) 'Vocabulary unexpectedly small'
Assert-Word (($vocabulary | Sort-Object -Unique).Count -eq $vocabulary.Count) 'Duplicate vocabulary entries'
foreach ($word in $vocabulary) { Assert-Word ($word -cmatch '^[A-Z]{5}$') "Invalid vocabulary word: $word" }
Assert-Word (([PocketArcade.WordGuessGame]::Feedback('APPLE','ALLEY') -join ',') -eq '2,1,0,1,0') 'Repeated letters over-credited'
Assert-Word (([PocketArcade.WordGuessGame]::Feedback('APPLE','ALLEE') -join ',') -eq '2,1,0,0,2') 'Exact matches did not consume letters first'
Assert-Word (([PocketArcade.WordGuessGame]::Feedback('BERRY','RIVER') -join ',') -eq '1,0,0,1,1') 'Misplaced duplicate handling failed'
Assert-Rejected { [PocketArcade.WordGuessGame]::Feedback('APPLE','abcde') } 'Lowercase feedback input accepted'
foreach ($seed in 1..100) {
    $wordGame=[PocketArcade.WordGuessGame]::new($seed)
    Assert-Word ($wordGame.Target -eq [PocketArcade.ArcadeWords]::Choose($seed)) 'Nondeterministic target'
    Assert-Word (-not $wordGame.Submit('ZZZZZ')) 'Nonword accepted'
    Assert-Word ($wordGame.Guesses.Count -eq 0) 'Rejected guess changed history'
    Assert-Word ($wordGame.Submit($wordGame.Target.ToLowerInvariant())) 'Valid lowercase guess rejected'
    Assert-Word ($wordGame.IsWon -and $wordGame.IsOver) 'Correct answer not terminal'
    Assert-Word (-not $wordGame.Submit($wordGame.Target)) 'Submission accepted after victory'
    $copy=[PocketArcade.WordGuessGame]::new($seed); $copy.Restore($wordGame.Guesses)
    Assert-Word ($copy.IsWon) 'Winning transcript failed to restore'
    Assert-Rejected { $copy.Restore([string[]]@($copy.Target,$copy.Target)) } 'Post-win transcript accepted'
    Assert-Word ($copy.IsWon -and $copy.Guesses.Count -eq 1) 'Invalid restore mutated existing game'
    $losing=[PocketArcade.WordGuessGame]::new($seed)
    $wrong=@($vocabulary | Where-Object { $_ -ne $losing.Target })[0]
    foreach ($attempt in 1..6) { Assert-Word ($losing.Submit($wrong)) 'Valid guess prematurely blocked' }
    Assert-Word ($losing.IsOver -and -not $losing.IsWon) 'Six misses did not finish game'
    Assert-Word (-not $losing.Submit($losing.Target)) 'Seventh attempt accepted'
    $hangman=[PocketArcade.HangmanGame]::new($seed)
    Assert-Word (-not $hangman.Guess('!')) 'Punctuation accepted as a letter'
    foreach ($letter in ($hangman.Word.ToCharArray() | Sort-Object -Unique)) { Assert-Word ($hangman.Guess($letter)) 'Correct new letter rejected' }
    Assert-Word ($hangman.IsWon -and $hangman.Mistakes -eq 0) 'Hangman win failed'
    Assert-Word (-not $hangman.Guess('A')) 'Post-game letter accepted'
    $hangmanCopy=[PocketArcade.HangmanGame]::new($seed); $hangmanCopy.Restore($hangman.Guessed)
    Assert-Word ($hangmanCopy.IsWon -and $hangmanCopy.VisibleWord -eq $hangman.VisibleWord) 'Hangman restore failed'
    Assert-Rejected { $hangmanCopy.Restore('AA') } 'Duplicate-letter save accepted'
    $hangmanLoss=[PocketArcade.HangmanGame]::new($seed)
    $misses=@([char[]]'ABCDEFGHIJKLMNOPQRSTUVWXYZ' | Where-Object { $hangmanLoss.Word.IndexOf($_) -lt 0 })
    foreach ($letter in $misses[0..5]) { Assert-Word ($hangmanLoss.Guess($letter)) 'Fresh wrong letter rejected' }
    Assert-Word ($hangmanLoss.IsOver -and -not $hangmanLoss.IsWon -and $hangmanLoss.Mistakes -eq 6) 'Hangman loss failed'
    $simon=[PocketArcade.SoundMemoryGame]::new($seed)
    Assert-Word ($simon.Press(-1).ToString() -eq 'Rejected') 'Invalid pad accepted'
    for ($round=1; $round -le 12; $round++) {
        $pattern=$simon.Pattern
        Assert-Word ($pattern.Length -eq $round) 'Sequence growth incorrect'
        for ($i=0; $i -lt $pattern.Length; $i++) {
            $result=$simon.Press($pattern[$i]).ToString()
            Assert-Word ($result -eq $(if ($i -eq $pattern.Length-1) {'NextRound'} else {'Accepted'})) 'Correct pattern rejected'
        }
        Assert-Word ($simon.CompletedRounds -eq $round -and $simon.InputIndex -eq 0) 'Completed-round counter incorrect'
        $simonCopy=[PocketArcade.SoundMemoryGame]::new($seed); $simonCopy.Restore($simon.CompletedRounds,$false)
        Assert-Word (($simonCopy.Pattern -join ',') -eq ($simon.Pattern -join ',')) 'Pattern save did not restore'
        $simonCopy.Restore($simon.CompletedRounds,$false)
        $nextPattern=$simon.Pattern
        foreach ($pad in $nextPattern) { $simon.Press($pad) | Out-Null; $simonCopy.Press($pad) | Out-Null }
        Assert-Word (($simonCopy.Pattern -join ',') -eq ($simon.Pattern -join ',')) 'Restored RNG diverged'
        # Return both games to this round's boundary for the next loop.
        $simon.Restore($round,$false)
    }
    $wrongPad=($simon.Pattern[0]+1)%4
    Assert-Word ($simon.Press($wrongPad).ToString() -eq 'Incorrect' -and $simon.IsOver) 'Wrong pad did not end game'
    Assert-Word ($simon.Press(0).ToString() -eq 'Rejected') 'Input accepted after pattern loss'
}
Write-Output "PASS: $script:assertions word/pattern model assertions. These test independent implementations, not original-app parity."
