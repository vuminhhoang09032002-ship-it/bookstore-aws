---
title : "Week 5 Worklog"
date : 2026-12-16
weight : 5
chapter : false
pre : " <b> 1.5. </b> "
---

**Dates:** 09/11/2026 – 13/11/2026 &emsp; **Topic:** Proposal, architecture and Amazon Cognito

### Week 5 goals

* Complete the proposal and architecture diagram.
* Authenticate users with Amazon Cognito.

### Tasks this week

| Day | Task | Start | Finish | Reference |
|---|---|---|---|---|
| Mon | Draw the architecture diagram, estimate cost, write the proposal | 09/11/2026 | 10/11/2026 | <https://docs.aws.amazon.com/wellarchitected/latest/serverless-applications-lens/> |
| Wed | Study Cognito User Pools, app clients, user groups and ID/Access tokens (JWT) | 11/11/2026 | 12/11/2026 | <https://docs.aws.amazon.com/cognito/> |
| Fri | **Lab:** create a user pool with Admin/Customer groups, sign in with the CLI to get a token | 13/11/2026 | 13/11/2026 | <https://docs.aws.amazon.com/cognito/> |

### Week 5 results

* The proposal and architecture were agreed by the team (see [section 2](../../2-proposal/)).
* Understood the Cognito sign-in flow and JWT contents (the `cognito:groups` claim).
* Obtained tokens with `aws cognito-idp initiate-auth` to call the API.
