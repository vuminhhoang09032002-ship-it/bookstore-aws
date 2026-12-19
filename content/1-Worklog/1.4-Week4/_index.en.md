---
title : "Week 4 Worklog"
date : 2026-12-16
weight : 4
chapter : false
pre : " <b> 1.4. </b> "
---

**Dates:** 02/11/2026 – 06/11/2026 &emsp; **Topic:** DynamoDB and analysing Bob's Used Books

### Week 4 goals

* Learn DynamoDB data modelling.
* Analyse the Bob's Used Books monolith and choose the project scope.

### Tasks this week

| Day | Task | Start | Finish | Reference |
|---|---|---|---|---|
| Mon | Study DynamoDB: partition/sort keys, GSIs, on-demand capacity, Query vs Scan | 02/11/2026 | 03/11/2026 | <https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/> |
| Wed | Read the Bob's Used Books sample (.NET monolith) and identify its domains | 04/11/2026 | 05/11/2026 | <https://github.com/aws-samples/bobs-used-bookstore-sample> |
| Fri | Team decision: extract the **BookInventory** microservice as serverless | 06/11/2026 | 06/11/2026 |  |

### Week 4 results

* Designed the `BookInventory` table with `BookId` as the key and a month-based GSI (`yyyyMM`) for paging.
* Understood the monolith and why BookInventory is a good first service to extract.
* Listed functional requirements: list, search, add, update books and upload cover images.
