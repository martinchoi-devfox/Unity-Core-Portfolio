# Unity / C# 기술 포트폴리오

**게임 클라이언트 개발 · 공통 프레임워크 · 멀티플랫폼 UI · 비동기 리소스 관리**

## 소개

이 자료는 실제 Unity 프로젝트에서 다뤘던 기술적 문제와 설계를 중심으로 구성한 코드 샘플입니다.
기존 프로젝트 전체를 공개하는 대신 핵심 흐름을 발췌하고, 프로젝트 전용 의존성 및 서비스 구현을 제거해 포트폴리오 검토용으로 재구성했습니다.

원본 프로젝트는 546개의 C# 파일로 구성되어 있으며, 여기에는 기술 검토에 적합한 10개 C# 샘플만 수록했습니다.

## 핵심 기술

| 분야 | 샘플 | 주요 내용 |
|---|---|---|
| 01. 아키텍처 | [EventDispatcher.cs](01_Architecture/EventDispatcher.cs) | R3 기반 타입 안전 메시지 전달, 구독 수명과 Dispose 관리 |
| 01. 아키텍처 | [AsyncGate.cs](01_Architecture/AsyncGate.cs) | WebGL PlayerLoop와 일반 플랫폼 SemaphoreSlim 기반 비동기 상호 배제 |
| 02. 리소스 관리 | [AddressableDownload.cs](02_Addressables/AddressableDownload.cs) | 다운로드 크기 조회, Union 의존성 다운로드, 바이트 진행률 및 핸들 해제 |
| 02. 리소스 관리 | [AddressableAssetCache.cs](02_Addressables/AddressableAssetCache.cs) | 중복 에셋 로딩 방지, 핸들 소유권, 배치 단위 프리로드 |
| 03. UI | [AdaptiveCanvasSafeArea.cs](03_ResponsiveUI/AdaptiveCanvasSafeArea.cs) | 화면 비율별 기준 해상도, CanvasScaler, Safe Area 앵커 계산 |
| 03. UI | [SwipePageResolver.cs](03_ResponsiveUI/SwipePageResolver.cs) | 드래그 속도 샘플링, 플릭 강도와 방향을 고려한 페이지 선택 |
| 03. UI | [NestedVerticalScrollRect.cs](03_ResponsiveUI/NestedVerticalScrollRect.cs) | 세로 자식 / 가로 부모 ScrollRect 간 제스처 라우팅 |
| 04. 입력 검증 | [AsyncInputValidator.cs](04_Validation/AsyncInputValidator.cs) | 동기 검증, 1초 디바운스, 요청 취소 및 오래된 응답 무효화 |
| 05. 애니메이션 | [AnimationBatchQueue.cs](05_Animation/AnimationBatchQueue.cs) | 순차 배치, 배치 내부 동시 이동, DOTween, 배속·스킵·타임아웃 |
| 06. 리플레이 | [ReplayClock.cs](06_Replay/ReplayClock.cs) | 반응형 시간과 진행률, 배속 변경, 탐색, 완료 처리 |

## 검토 추천 순서

1. AddressableDownload / AddressableAssetCache — 리소스 운영과 비동기 처리
2. AdaptiveCanvasSafeArea — 멀티플랫폼 화면 대응
3. EventDispatcher / AsyncGate — 구조 및 플랫폼 추상화
4. AsyncInputValidator — UI 상태 관리와 비동기 응답 처리
5. AnimationBatchQueue / ReplayClock — 게임 콘텐츠에서 활용한 시간·연출 제어 방식
6. SwipePageResolver / NestedVerticalScrollRect — 입력 UX 구현

## 기술 환경 및 사용 범위

- Unity 6 계열을 대상으로 하는 C# 검토용 샘플
- Unity uGUI, Addressables, UniTask, R3, DOTween 사용
- Portfolio.* 네임스페이스로 정리
- 샘플 간 최소 의존성, 실제 서비스에 접속하는 코드 없음
- 실제 프로젝트의 에셋, 서버/프로토콜, 환경 설정, 결제·인증 로직, 배포 정보, 외부 라이브러리 원본을 포함하지 않음

이 자료는 전체 게임 프로젝트나 실행 가능한 Unity 프로젝트가 아닙니다.
동작 확인 시 필요한 패키지를 설치한 별도의 Unity 프로젝트에 샘플을 넣고, UI 및 Addressables 설정을 구성해야 합니다.
원본 구현과 포트폴리오용 보완 사항은 [원본 대응 및 검토 가이드](REVIEW_GUIDE.md)에 구분했습니다.

## 작성 및 검증 범위

- 기존 소스의 구조와 실제 구현 패턴을 기반으로 AI 보조를 통해 독립적인 코드 샘플로 재구성했습니다.
- 일부 예외 처리, 운영 환경 분리, 취소/정리 처리 등은 포트폴리오용으로 보완했습니다. 이를 기존 서비스에 그대로 적용했다는 의미는 아닙니다.
- 실제 Unity 환경에서 컴파일·실행·성능 벤치마크는 하지 않았습니다.
- 수록 범위에 대한 최종 공개 권한 및 실제 담당 기여 범위는 제출자가 확인해야 합니다.
