# VECTOR LAB

웹 기반 자동차 물리 연구 및 주행 테스트 프로젝트. 현재 v0.2 프로토타입을 개발 기반으로 이전하는 단계이며 실차 검증 또는 연체 물리 구현 완료를 뜻하지 않는다.

## 개발 환경

Node.js 24 LTS와 npm, 최신 Chromium 계열 브라우저를 사용한다. 현재 외부 npm 의존성은 없다.

```bash
npm ci
npm run dev
```

http://127.0.0.1:5173 에 접속한다. ES module 구조이므로 index.html을 직접 더블클릭하지 않는다.

```bash
npm run verify
npm run preview
```

verify는 구문 검사, 단위 테스트, 정적 빌드를 수행한다. 배포 파일은 dist/이며 preview는 4173 포트를 사용한다. PORT 환경 변수로 변경 가능하다. 정적 호스팅에 배포할 수 있지만 자동 공개 배포는 설정하지 않았다.

## 구조

- src/main.js: 기존 시뮬레이션과 Canvas 렌더링/UI 연결부 (이전 단계)
- src/core/math.js: 벡터/쿼터니언
- src/vehicle/config.js: 기존 차량 파라미터
- src/assets/: GLB 파서 및 기본 모델
- scripts/: 개발 서버, 정적 빌드, 구문 검증
- test/: Node 내장 테스트
- legacy/v0.2/index.html: 변경 없는 원본
- docs/: 아키텍처, 개발 로드맵, 에셋 정책

기능을 새로 구현하기보다 구조 및 재현 가능한 개발 환경을 우선한다. 기존 프로토타입은 legacy에서 독립 실행할 수 있다.

[개발 구조](docs/architecture.md) · [로드맵](docs/roadmap.md) · [에셋 정책](docs/assets.md)
