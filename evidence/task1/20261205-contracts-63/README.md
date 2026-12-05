# MQTT 공통 계약 분리 검증

2026-12-05에 Windows와 .NET SDK 10.0.401에서 [Issue #63](https://github.com/inhhlee/amr-control-system-demo/issues/63)을 검증했다. 비교 기준은 `develop`의 `4aa0b8a`, 변경본은 여기에서 분기한 `feature/63-extract-amr-contracts`의 작업 트리다.

| 항목 | 결과 |
| --- | --- |
| 솔루션 빌드 | 경고 0건, 오류 0건 |
| 전체 자동시험 | 통신 844건, 관제 GUI 84건, Core 16건, 지도 72건, 시뮬레이터 250건. 총 1,266건 통과, 실패·생략 0건 |
| 계약 회귀 | [WireContractTests.cs](../../../tests/Amr.Communication.Tests/Contracts/WireContractTests.cs)에서 5종 메시지 JSON, 선택 필드 생략, 토픽과 구독 필터, 수신 출력의 시각·필드명을 검증 |
| 실행 파일 비교 | 기존·변경 콘솔 및 시뮬레이터를 로컬 MQTT v5 시험 상대와 연결했다. 13개 시나리오에서 도움말·오류·종료 코드, MOVE/STOP/RESET 발행, 구독·검증 거부, 대화형 명령, 도착 ACK를 비교했다. 실행마다 달라지는 ID·시각·포트를 정규화한 뒤 세 비교 묶음이 각각 일치했다. [시나리오와 캡처 해시](wire-cli-verification.json) |

이번 실행은 Docker Mosquitto 연동을 포함하지 않는다. 실브로커에서 한 관제로 두 장비를 개별 제어하는 시험은 [Issue #64](https://github.com/inhhlee/amr-control-system-demo/issues/64)의 완료 기준이다.

작업 폴더에서 아래 명령으로 빌드와 자동시험을 재실행할 수 있다.

```powershell
dotnet build AmrControlSystem.slnx
dotnet test AmrControlSystem.slnx --no-build
```
