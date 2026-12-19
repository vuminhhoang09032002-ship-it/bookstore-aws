---
title : "Week 9 Worklog"
date : 2026-12-16
weight : 9
chapter : false
pre : " <b> 1.9. </b> "
---

**Dates:** 07/12/2026 – 11/12/2026 &emsp; **Topic:** Deployment, system testing and CI/CD

### Week 9 goals

* Deploy both stacks to AWS and test the whole system.
* Automate with GitHub Actions.

### Tasks this week

| Day | Task | Start | Finish | Reference |
|---|---|---|---|---|
| Mon | `cdk bootstrap`, deploy `AuthenticationStack` then `BookInventoryServiceStack`; separate environments via `STACK_POSTFIX` | 07/12/2026 | 08/12/2026 | <https://docs.aws.amazon.com/cdk/v2/guide/> |
| Wed | Create Customer/Admin users and test the 5 APIs, authorisation (401/403) and image upload | 09/12/2026 | 10/12/2026 | <https://docs.aws.amazon.com/apigateway/> |
| Fri | Write a GitHub Actions workflow to build, test and deploy | 11/12/2026 | 11/12/2026 | <https://docs.github.com/actions> |

### Week 9 results

* The system runs on AWS; the test cases are recorded in [section 5.5](../../5-workshop/5.5-testing/).
* Understood the difference between 401 (missing token) and 403 (denied by the authorizer).
* Have a sample CI/CD pipeline for the project.
