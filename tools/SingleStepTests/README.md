# プロジェクトの概要
`SingleStepTests` により `RetroEmu.Core.Z80.Z80Cpu` クラスを検証する。

# 事前準備
下記リポジトリを任意の場所にクローンする。
```
https://github.com/SingleStepTests/z80
```

# 実行方法
```sh
dotnet run -c Release --project tools/SingleStepTests/SingleStepTests -- "<クローンしたパス>/v1"
```
