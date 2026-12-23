# Run from the Unity root after replacing a single-sprite PNG or RoomGoods.
# Record solid ink, excluding faint antialiasing and soft painted shadows.
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
function Measure-TidyInk($image,$id,$left,$top,$width,$height) {
    $x0=$width; $x1=0; $y0=$height; $y1=0
    $bottom=New-Object int[] $width
    for($y=0;$y -lt $height;$y++) {
        for($x=0;$x -lt $width;$x++) {
            if($image.GetPixel(($left+$x),($top+$y)).A -lt 96){continue}
            $bottom[$x]=$y+1
            if($x -lt $x0){$x0=$x}
            if($y -lt $y0){$y0=$y}
            if($x -ge $x1){$x1=$x+1}
            if($y -ge $y1){$y1=$y+1}
        }
    }
    if($x1 -le $x0){throw "No ink in $id"}
    # The lower convex hull suffices to find the first contact for any
    # upright tilt. Include both bottom corners of each opaque pixel.
    $hull=New-Object 'System.Collections.Generic.List[System.Drawing.Point]'
    for($x=$x0;$x -le $x1;$x++) {
        $depth=if($x -lt $width){$bottom[$x]}else{0}
        if($x -gt 0){$depth=[Math]::Max($depth,$bottom[$x-1])}
        if(!$depth){continue}
        $y=$y1-$depth
        while($hull.Count -ge 2) {
            $a=$hull[$hull.Count-2]; $b=$hull[$hull.Count-1]
            if(($b.X-$a.X)*($y-$a.Y) -gt ($b.Y-$a.Y)*($x-$a.X)){break}
            $hull.RemoveAt($hull.Count-1)
        }
        $hull.Add([Drawing.Point]::new($x,$y))
    }
    $foot=foreach($p in $hull){
        [Math]::Round(($p.X-$x0)/($x1-$x0),6)
        [Math]::Round($p.Y/($y1-$y0),6)
    }
    [ordered]@{id=$id;left=[Math]::Round($x0/$width,6);bottom=[Math]::Round(1-$y1/$height,6);
        right=[Math]::Round($x1/$width,6);top=[Math]::Round(1-$y0/$height,6);foot=$foot}
}
$art=foreach($file in Get-ChildItem Assets/_Project/Art/Items -Filter *.png | Sort-Object Name) {
    $image=[Drawing.Bitmap]::FromFile($file.FullName)
    try {Measure-TidyInk $image $file.BaseName 0 0 $image.Width $image.Height} finally {$image.Dispose()}
}
$image=[Drawing.Bitmap]::FromFile("$pwd/Assets/_Project/Resources/Tidy/RoomGoods.png")
try {
    $ids='Bin','Mud','Dust','Rug','Poster','Chair','Table','Lamp','Flowers'
    $step=$image.Width/3
    for($i=0;$i -lt 9;$i++){
        $art+=Measure-TidyInk $image ("Prop_"+$ids[$i]) (($i%3)*$step+2) ([Math]::Floor($i/3)*$step+2) ($step-4) ($step-4)
    }
} finally {$image.Dispose()}
$json=ConvertTo-Json -Depth 4 -Compress -InputObject @{sprites=$art}
[IO.File]::WriteAllText("$pwd/Assets/_Project/Resources/Tidy/InkBounds.json",$json)
