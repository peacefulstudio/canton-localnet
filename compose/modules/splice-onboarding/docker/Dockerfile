# Copyright (c) 2026, Digital Asset (Switzerland) GmbH and/or its affiliates. All rights reserved.
# SPDX-License-Identifier: 0BSD

FROM sgaunet/jwt-cli:1.2.2@sha256:f49f1b56f810b7c61c0085dc5457a1fb0bfb77b98e0954bb6d6db53617ef1452 AS jwtcli

FROM alpine:3.25@sha256:69447917796609cfd4bc55d0e4989e311549510ca3c5ee4eb768e25dce5f78bc
COPY --from=jwtcli /jwt-cli /usr/bin/jwt-cli
RUN apk add --no-cache jq curl bash
ENTRYPOINT ["/bin/bash"]
