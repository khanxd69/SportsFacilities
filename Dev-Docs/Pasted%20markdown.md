**Sports Facilities Management & Booking Platform**

**System Architecture & Product Framework**

 

**Prototype Reference Name: Bahria Sports Facilities Platform**
 Status: Prototype Architecture
 Purpose: Master framework for designing, developing, and validating the web application before MVP development.



# 1. Document Purpose

This document defines the functional architecture, organizational hierarchy, access model, membership system, booking system, administration structure, staff operations, payment model, reporting structure, and data principles for the Sports Facilities Management Platform.

The application is designed for a sports organization operating multiple sports facilities and services under a centralized administration.

The name Bahria is being used only as a temporary/test organization name for the prototype and should not be treated as the final organization name.

# 2. Core System Philosophy

The platform should be designed around five fundamental concepts: Facility, Listing, Membership, Booking, and User Role.

A facility represents an organizational/operational unit.

A listing represents an individual sport/service offered by a facility.

A membership represents a user's entitlement to specific facilities/listings.

A booking represents a reservation for a specific time.

A role determines what a user can see and do in the system.

# 3. High-Level Architecture

SPORTS ORGANIZATION
 │
 ├── Administration
 │   ├── Head of Sports
 │   ├── Chiefs
 │   │   └── Staff
 │   └── Audit System
 │
 ├── Customer System
 │   ├── Bachelor Students
 │   ├── Master Students
 │   └── Outsiders
 │
 ├── Facilities
 │   ├── Gymnasium Facility
 │   ├── Squash & Outdoor Sports Facility
 │   └── Golf Facility
 │
 ├── Membership System
 │   ├── Gymnasium Membership
 │   └── Golf Membership
 │
 ├── Booking System
 ├── Payment System
 ├── Attendance System
 └── Reporting System

# 4. Facility Architecture

## Facility 1 — Gymnasium

Responsible Chief: Gymnasium Chief

·         Badminton

·         Basketball

·         Table Tennis

·         Gym

·         Swimming Pool

·         Volleyball

## Facility 2 — Squash & Outdoor Sports

Responsible Chief: Squash Chief

·         Padel

·         Padel Court

·         Tennis

·         Pickleball

·         Squash

·         Football

·         Futsal

·         Cricket

·         Cricket Ground

## Facility 3 — Golf

Responsible Chief: Golf Chief

·         18-Hole Golf Course

·         Golf Range

Golf is intentionally simplified for the prototype. The Golf section primarily acts as an information/discovery section showing timings, pricing, membership information, and updates.

# 5. Important Facility vs Membership Relationship

Gymnasium Membership
 │
 ├── Gymnasium Facility
 │   ├── Badminton
 │   ├── Basketball
 │   ├── Table Tennis
 │   ├── Gym
 │   ├── Swimming Pool
 │   └── Volleyball
 │
 └── Squash & Outdoor Sports Facility
     ├── Padel
     ├── Padel Court
     ├── Tennis
     ├── Pickleball
     ├── Squash
     ├── Football
     ├── Futsal
     ├── Cricket
     └── Cricket Ground
 
 Golf Membership
 │
 └── Golf Facility
     ├── 18-Hole Golf Course
     └── Golf Range

# 6. Customer/User Types

There are three customer categories: Bachelor Student, Master Student, and Outsider.

These categories are fixed for the current system. A user's category does not change from Bachelor to Master within the same account.

If the organization's real-world process requires a person to register again under a different academic level, the platform should preserve this behavior. Historical records must remain associated with the original account/category.


# 6A. Customer Registration, Identity, and Family Membership Model

The customer onboarding and membership model differs between Bachelor/Master Students and Outsiders. This distinction must remain consistent across registration, authentication, membership, member verification, family membership, booking, payment, and notifications.

## 6A.1 Bachelor and Master Student Registration

Bachelor and Master Students are verified users of the organization and must provide the following information during registration:

- Full Name
- P Number
- Email Address
- Designation
- Phone Number

The P Number is the primary organizational identity reference for the Bachelor/Master Student account. After registration/verification, the system sends the user's login credentials through the registered email address.

The system must associate the student's account with their P Number and generated system identity. The P Number is used together with the user's name and generated membership/member identity when membership access is verified.

## 6A.2 Outsider Registration

Outsiders follow the same general account registration process but are not required to provide a P Number. Their account is identified through the information collected during registration and the system-generated user/member identity.

Outsiders cannot add family members to their account.

## 6A.3 Family Membership for Bachelor and Master Students

When a Bachelor or Master Student purchases an eligible membership, the membership is associated with the primary student's account. The membership may also cover eligible immediate family members:

- Son
- Daughter
- Wife
- Parents

The primary student pays for the membership once according to the applicable membership plan. Eligible family members are then added under the primary student's membership relationship rather than purchasing separate primary memberships.

Each family member receives a separate membership/card identity for verification and access. All family member records remain linked to the primary student's account and P Number.

Conceptually:

    Bachelor/Master Student
            │
            │ P Number / Primary Account
            ▼
       Primary Membership
            │
      ┌─────┼──────────────┐
      ▼     ▼      ▼       ▼
     Son  Daughter  Wife  Parents
      │     │      │       │
      └─────┴──────┴───────┘
             │
             ▼
     Individual Family Cards

Each individual family member must have their own identity/card record so that staff can verify the actual person presenting for access. The primary student's P Number remains the parent/primary membership reference.

## 6A.4 Family Member Addition

Bachelor and Master Students can add eligible family members manually from their dashboard. The family-member workflow should collect the information required by the organization to identify the family member and associate the record with the primary student's membership.

The primary user should be able to see:

- Family member name
- Relationship to primary student
- Individual member/card identity
- Membership/access status
- Relevant expiry/status information

Family members must not be treated as independent primary membership owners.

## 6A.5 Outsider Membership Rule

An Outsider membership applies only to the Outsider who purchased the membership. It does not extend to their spouse, children, parents, or other family members. Outsiders cannot create family-member membership records.

Conceptually:

    Outsider
       │
       ▼
  Own Membership
       │
       ▼
  Own Member Card

No family-member branch exists for Outsiders.

# 6B. Booking Rules by Customer Category

Booking behavior must be separated from the membership ownership model. Membership affects eligibility, access rules, and pricing where configured, but an Outsider can book personally whether or not they have a membership.

## 6B.1 Outsider Booking

An Outsider signs up, logs into the platform, selects an available facility/listing and books the slot for themselves. The booking is recorded under the Outsider's own account/name.

The Outsider does not need to purchase a membership before making a normal booking. If the Outsider has an active membership, the booking is still made for the Outsider personally; the membership may affect the applicable access rule or price where configured.

The booking workflow is therefore:

    Outsider Signup
          ↓
       Login
          ↓
    Select Facility
          ↓
    Select Listing
          ↓
    Select Date/Time
          ↓
    Check Availability
          ↓
    Apply Applicable Price/Access Rule
          ↓
       Payment
          ↓
    Booking Confirmed
          ↓
    Booking/Status Communication

All booking confirmations, status changes, and relevant communication are associated with the Outsider's own account.

## 6B.2 Bachelor/Master Student Booking

Bachelor and Master Students book through their own accounts. The system identifies the user's category, membership status, applicable access rules, and booking eligibility before confirming the booking. Where family-member booking/access is supported by the configured membership rules, the relevant individual family member must be identified rather than treating the whole family as one person.

The existing rule remains unchanged: members may make additional paid bookings, while protected member-access slots cannot be sold as normal paid slots.

# 6C. Identity and Verification Model

The identity model must distinguish between the primary student account, individual family members, and Outsider accounts.

### Bachelor/Master Student

Primary verification reference:

    Name + P Number + System-Generated Member/Card Identity

### Family Member

Verification reference:

    Family Member Name + Individual Member/Card Identity
                         + Linked Primary Student P Number

### Outsider

Verification reference:

    Outsider Name + System-Generated User/Member Identity

The system must never assume that possession of a primary student's P Number alone proves that the person presenting is an eligible family member. The individual family member record/card must be checked as well.

# 6D. Updated Authentication and Account Flow

The customer authentication experience should reflect the three customer categories without exposing administrative roles through public registration.

    Landing Page
          │
      ┌───┴────┐
      ▼        ▼
    Sign Up   Login
      │        │
      ▼        ▼
    Customer  Customer Authentication
    Type
      │
   ┌──┼────────────┐
   ▼  ▼            ▼
 Bachelor Master  Outsider
   │     │          │
   │     │          └── No P Number
   │     │
   └─────┴── P Number Required
          │
          ▼
   Credentials sent by email
          │
          ▼
      Customer Dashboard

Internal roles (Head of Sports, Chief, Staff) continue to use their controlled/internal account provisioning and role-based authentication. They are not selectable as public customer registration categories.

# 6E. Membership and Account Relationship Summary

| Customer Type | P Number | Membership Scope | Family Members | Booking |
|---|---|---|---|---|
| Bachelor Student | Required | Primary student + eligible family | Allowed | Own account; subject to access/booking rules |
| Master Student | Required | Primary student + eligible family | Allowed | Own account; subject to access/booking rules |
| Outsider | Not required | Outsider only | Not allowed | Can book without membership; membership may affect applicable rules/pricing |

This distinction must remain consistent throughout the SRS, database model, API design, authentication flow, membership module, booking module, staff verification interface, and UI/UX design.

# 7. Customer Account States

User
 │
 ├── Member
 └── Non-Member
 
 Membership status:
 Pending
 Active
 Expired
 Cancelled
 Rejected
 grace period

# 8. Membership Architecture

## Gymnasium Membership

Covers Gymnasium Facility and Squash & Outdoor Sports Facility. Exact access rights are determined by user category, listing, day, time, and membership rules.

## Golf Membership

Covers 18-Hole Golf Course and Golf Range. Golf membership is restricted according to the defined eligibility rules, with Master students being the current intended eligible category.

# 9. Membership Access Model

Membership does not mean unlimited access at all times. It provides entitlement according to configured rules.

User
 ↓
 Membership
 ↓
 Facility
 ↓
 Listing
 ↓
 Day
 ↓
 Time
 ↓
 Access Eligibility

# 10. Member Booking Model

Membership = Access entitlement
 Booking    = Reservation

A member can use included access during designated membership hours and can also book another available paid slot according to the applicable member booking price.

# 11. Member Access Protection

|     |
| --- |

**Time**

|     |
| --- |

**Access   Type**

|     |
| --- |

**Paid   Booking**

|     |
| --- |

**4–5   PM**

|     |
| --- |

Member   Access

|     |
| --- |

Not   available

|     |
| --- |

**5–6   PM**

|     |
| --- |

Member Access

|     |
| --- |

Not available

|     |
| --- |

**6–7   PM**

|     |
| --- |

Paid   Booking

|     |
| --- |

Available

|     |
| --- |

**7–8   PM**

|     |
| --- |

Paid Booking

|     |
| --- |

Available

 

# 12. User Pricing

·         Bachelor Member Booking

·         Master Member Booking

·         Outsider Member Booking

·         Bachelor Non-Member Booking

·         Master Non-Member Booking

·         Outsider Non-Member Booking

Pricing should be configurable by facility, listing, user category, membership status, and booking type.

# 13. Schedule Architecture

The general sports booking system uses hourly slots.

4:00 PM – 5:00 PM
 5:00 PM – 6:00 PM
 6:00 PM – 7:00 PM
 7:00 PM – 8:00 PM

# 14. Capacity-Based Listings

Gym
 5:00–6:00 PM
 Capacity: 30

Multiple users can occupy the same hourly slot until the defined capacity is reached. The prototype will not model individual courts/tables/resources.

# 15. Booking Architecture

Booking
 ├── User
 ├── Listing
 ├── Date
 ├── Time Slot
 ├── User Category
 ├── Booking Type
 ├── Price
 ├── Payment
 ├── Status
 └── Created By

# 16. Booking Status

Available
     ↓
 Booking Attempt
     ↓
 Confirmed
     ↓
 Checked In / Completed
 
 Alternative:
 Booking → Cancelled
 Booking → No-show

# 17. Concurrent Booking Protection

If multiple users attempt to reserve the same slot, the current prototype rule is a 5-second booking completion window. The first successfully completed transaction receives the slot. The unsuccessful transaction receives a slot-unavailable result and its payment is refunded/voided according to the payment integration.

# 18. Booking Cancellation

Users may cancel bookings up to 24 hours before the booking start time. After the deadline, normal user cancellation is disabled.

# 19. Offline Booking

Walk-in Customer
 ↓
 Staff
 ↓
 Select Listing
 ↓
 Select Date
 ↓
 Select Time
 ↓
 Select User
 ↓
 Payment Method: Cash
 ↓
 Booking Confirmed

# 20. Staff Booking Restrictions

·         Create bookings for today

·         Create future bookings

·         Manage assigned-listing bookings

·         Add offline bookings

·         Record cash payments

Staff cannot modify past events.

# 21. Staff Listing Permissions

Gymnasium Chief
 │
 ├── Staff A
 │   ├── Badminton ✓
 │   └── Table Tennis ✓
 │
 ├── Staff B
 │   └── Basketball ✓
 │
 └── Staff C
     ├── Gym ✓
     └── Swimming ✓

# 22. Staff Account Architecture

Staff
 ├── Identity
 ├── Login credentials
 ├── Chief
 ├── Facility
 ├── Assigned Listings
 └── Status

# 23. Staff Membership Verification

·         View active memberships

·         Search active members

·         Verify member identity

·         Check membership validity

·         Cannot  approve membership

·         verify physical documents

·          change membership details

·         Staff cannot activate memberships

# 24. Membership Application Workflow

User
  ↓
 Membership Application
  ↓
 Digital Documents
  ↓
 Application Submitted
  ↓
 Chief Review
  ↓
 Physical Documents Submitted
  ↓
 Approval
  ↓
 Payment
  ↓
 Membership Activated

# 25. Documents

·         CNIC copy

·         Medical documentation

·         Required forms

·         Other organization-defined documents

Document statuses can include Submitted(by staff), Verified(by chief), Rejected(by chief), and Requires Correction.

# 26. Physical Document Verification

Verified By
 Chief ID
 Date
 Time
 Document
 Verification Status

Physical documents are verified by the Chief only. Staff cannot perform this operation.

# 27. Membership Payment

Payment Initiated
       ↓
 Bank API
       ↓
 Payment Confirmed
       ↓
 Membership Activated

The backend should verify the bank/payment gateway response. The prototype may use a simulated gateway if the live API is not yet connected.

# 28. Membership Activation Rule

Required Documents
         +
 Approval
         +
 Successful Payment
         ↓
 ACTIVE MEMBERSHIP

# 29. Membership Renewal

ACTIVE
  ↓
 EXPIRED
  ↓
 3-DAY GRACE PERIOD
  ↓
 INACTIVE

·         Member retains facility access during the grace period.

·         Member can renew without resubmitting original documents.

·         After the grace period, membership becomes inactive.

·         The member can still renew later.

·         Membership data remains stored permanently.

# 30. Membership History

Membership #001
 Jan–Dec 2026
 Expired
 
 Membership #002
 Jan–Dec 2027
 Active

# 31. Permanent Member ID

Every member receives a unique system-generated Member ID.

MEM-000102

The Member ID should be the primary membership reference. CNIC remains identity information.

# 32. Administration Hierarchy

Head of Sports
 │
 ├── Gymnasium Chief
 │   └── Staff
 │
 ├── Squash Chief
 │   └── Staff
 │
 └── Golf Chief
     └── Staff

# 33. Head of Sports

·         Manage all listings

·         Manage members

·         Manage membership applications

·         Create Chiefs

·         View staff attendance

·         Manage bookings and memberships

·         View revenue

·         Generate reports

·         View all facilities

·         View audit information

# 34. Head of Sports Dashboard

·         Total Members

·         Active Memberships

·         Pending Applications

·         Month’s Bookings (filter to search  all bookings)

·         Month’s Revenue

·         Monthly Revenue

·         Staff Present

·         Upcoming Bookings

·         Revenue trend

·         Booking volume

·         Facility usage

·         User category distribution

# 35. Listing Management — Head of Sports

·         Name

·         Facility

·         Chief

·         Description

·         Photos

·         Pricing

·         Timings

·         Membership access rules

·         Booking rules

·         Capacity

·         Status

Head of Sports can create and edit listings, pricing, timings, photos, descriptions, and availability.

# 36. Chief Management

Head of Sports can create Chief accounts. The system generates credentials. Chief receives a username/temporary password and changes the password after first login.

Chief identity is tied to the facility/position. If a new person takes over, the password can be changed/handover performed while audit records preserve the actual actor identity.

# 37. Chief Permissions

·         Edit assigned listings

·         Change photos

·         Change listing names

·         Change pricing

·         Change timings

·         Manage bookings

·         Manage facility memberships

·         Review relevant membership applications

·         Verify physical documents

·         Create Staff

·         Assign Staff to listings

Chief cannot access another Chief's facility operations.

# 38. Staff Permissions

·         Manage assigned listing bookings

·         Create today's bookings

·         Create future bookings

·         Add offline bookings

·         Record cash payments

·         Search active memberships

·         Verify active membership status

·         View own attendance

·         Cannot delete records

·         Cannot modify past bookings

·         Cannot approve memberships

·         Cannot verify physical documents

·         Cannot change pricing

·         Cannot change listing information

·         Cannot change membership rules

·         Cannot create Chief accounts

# 39. Staff Attendance

Prototype: attendance can be represented in the administrative interface. MVP: attendance is sourced from automated biometric machines.

Biometric Machine
        ↓
 Attendance Data
        ↓
 System
        ↓
 Staff Attendance Reports

# 40. Golf Prototype Architecture

## 18-Hole Golf Course

·         Description

·         Course information

·         Membership information

·         Timings

·         Pricing

·         Updates

## Golf Range

·         Description

·         Timings

·         Pricing

·         Membership access information

·         Updates

The prototype does not implement detailed Golf booking.

# 41. Golf Range Payment

Golf Range onsite operations use cash. The prototype should communicate that payment is available onsite. Detailed bucket inventory/ball tracking is deferred.

# 42. Payment Architecture

## Online

Bank/payment gateway API.

## Cash

Recorded by authorized operational Staff/Chief.

Payment ID
 Amount
 Method
 Status
 Date
 User
 Booking/Membership
 Recorded By

# 43. Zero-Trust Data Model

Operational data is treated as immutable. No user, Staff, Chief, or Head of Sports should be able to permanently delete operational records.

·         Bookings

·         Payments

·         Memberships

·         Applications

·         Document verification

·         Attendance

·         Audit records

·         Staff actions

Use status changes instead of deletion: Active, Cancelled, Expired, Rejected, Suspended, Archived.

# 44. Audit Trail

Audit Event
 
 User:
 Chief-GYM-001
 
 Action:
 Physical Document Verified
 
 Entity:
 Membership Application #APP-00128
 
 Timestamp:
 12 Aug 2026 14:32
 
 Previous Status:
 Pending Verification
 
 New Status:
 Verified

Audit records are protected from deletion/modification.

# 45. Revenue Reporting

·         Month

·         Date range

·         Facility

·         Listing

·         User category

·         Membership

·         Booking

·         Payment method

·         Membership revenue

·         Booking revenue

·         Cash revenue

·         Online revenue

·         Total bookings

·         Active members

·         New memberships

·         Expired memberships

·         Revenue by facility/listing

·         Staff attendance

·         Facility usage

# 46. Reporting Philosophy

Reports use historical transaction values. If pricing changes, old transactions retain their original charged amount.

Old Booking = Rs. 500
 New Price    = Rs. 700
 
 Old booking remains Rs. 500

# 47. Core Data Relationships

Organization
     │
     └── Facility
           │
           ├── Chief
           │     └── Staff
           │           └── Listing Permissions
           │
           └── Listing
                 │
                 ├── Schedule
                 ├── Pricing
                 ├── Capacity
                 └── Bookings
 
 User
  │
  ├── Membership Applications
  ├── Memberships
  ├── Bookings
  ├── Payments
  └── Documents
 
 Everything
     ↓
 Audit Trail

# 48. Recommended Core Entities

|     |
| --- |

**Entity**

|     |
| --- |

**Core   Fields**

|     |
| --- |

**Users**

|     |
| --- |

user\_id,   member\_id, name, category, contact, identity, status

|     |
| --- |

**Facilities**

|     |
| --- |

facility\_id,   name, description, chief\_id, status

|     |
| --- |

**Listings**

|     |
| --- |

listing\_id,   facility\_id, name, description, photos, pricing, schedule, capacity, status

|     |
| --- |

**Chiefs**

|     |
| --- |

chief\_id,   account reference, facility\_id, status

|     |
| --- |

**Staff**

|     |
| --- |

staff\_id,   account reference, chief\_id, status

|     |
| --- |

**Staff   Listing Permissions**

|     |
| --- |

staff\_id,   listing\_id, permission status

|     |
| --- |

**Memberships**

|     |
| --- |

membership\_id,   user\_id, type, start\_date, expiry\_date, status

|     |
| --- |

**Membership   Applications**

|     |
| --- |

application\_id,   user\_id, type, status, approval information

|     |
| --- |

**Documents**

|     |
| --- |

document\_id,   application\_id, type, submission, verification status, verified\_by,   verified\_at

|     |
| --- |

**Bookings**

|     |
| --- |

booking\_id,   user\_id, listing\_id, date, start/end time, type, price, status, created\_by

|     |
| --- |

**Payments**

|     |
| --- |

payment\_id,   user\_id, booking/membership reference, amount, method, status, gateway   reference, created\_by

|     |
| --- |

**Attendance**

|     |
| --- |

attendance\_id,   staff\_id, date, check-in, check-out, source

|     |
| --- |

**Audit   Logs**

|     |
| --- |

audit\_id,   actor, action, entity, entity\_id, timestamp, previous/new state

 

# 49. Role-Based Access Control

Head of Sports
 scope = SYSTEM
 
 Chief
 scope = FACILITY
 
 Staff
 scope = ASSIGNED LISTINGS

The backend must enforce authorization independently of the frontend.

# 50. Prototype Navigation Architecture

## Customer

Home
 ├── Facilities
 │   ├── Gymnasium
 │   ├── Squash & Outdoor Sports
 │   └── Golf
 ├── Memberships
 ├── Bookings
 ├── My Membership
 ├── My Bookings
 └── Profile

## Head of Sports

Dashboard
 ├── Facilities / Listings
 ├── Members
 ├── Membership Applications
 ├── Memberships
 ├── Bookings
 ├── Chiefs
 ├── Staff
 ├── Attendance
 ├── Revenue
 ├── Reports
 └── Audit Logs

## Chief

Dashboard
 ├── My Facility
 ├── Listings
 ├── Bookings
 ├── Memberships
 ├── Applications
 ├── Staff
 ├── Staff Permissions
 ├── Attendance
 └── Reports

## Staff

Dashboard
 ├── Assigned Listings
 ├── Today's Bookings
 ├── Upcoming Bookings
 ├── Create Booking
 ├── Cash / Offline Booking
 ├── Active Members
 └── My Attendance

# 51. Prototype Scope

## Customer

·         Registration

·         Login

·         Facility discovery

·         Listing discovery

·         Membership discovery

·         Membership application

·         Document upload

·         Membership status

·         Booking

·         Payment simulation/integration representation

·         Booking cancellation

·         Membership renewal

·         Active membership access

## Head of Sports

·         Dashboard

·         Listing management

·         Member management

·         Application approval

·         Chief creation

·         Booking management

·         Revenue dashboard

·         Reporting interface

·         Attendance view

·         Audit view

## Chief

·         Facility dashboard

·         Listing editing

·         Pricing/timing management

·         Membership/application management

·         Physical document verification

·         Staff creation

·         Staff listing assignment

·         Booking management

## Staff

·         Assigned listing dashboard

·         Today's bookings

·         Future bookings

·         Offline booking

·         Cash payment

·         Active member search

·         Membership verification

·         Attendance view

# 52. Explicitly Deferred to MVP

·         Individual court/resource allocation

·         Advanced resource management

·         Complex Golf booking

·         Golf bucket inventory

·         Automated biometric integration

·         Advanced payment reconciliation

·         Complex refunds

·         Advanced cancellation policies

·         Advanced notification infrastructure

·         Detailed accounting

·         Advanced analytics

·         Complex capacity optimization

·         Multi-resource scheduling

·         Automated physical document verification

The prototype should create architectural placeholders where necessary without implementing these systems.

# 53. Development Principle

Prototype simplifications should not force an architectural rewrite during MVP.

Prototype:
 Badminton → Hourly capacity
 
 Future MVP:
 Badminton
 ├── Court 1
 ├── Court 2
 ├── Court 3
 └── Court 4

Prototype:
 Golf Range → Information listing
 
 Future:
 Golf Range
 → Access sessions
 → Bays
 → Buckets
 → Ball tracking

# 54. Non-Negotiable Business Rules

1.       There are three operational facilities.

2.       Each facility has one Chief responsible for it.

3.       Chiefs manage Staff.

4.       Staff can receive listing-specific permissions.

5.       There are two memberships.

6.       Gymnasium Membership covers Gymnasium + Squash/Outdoor Sports.

7.       Golf Membership is separate.

8.       Membership provides configured access according to user type and timings.

9.       Members can make additional paid bookings.

10.   Protected member-access slots cannot be sold as normal paid slots.

11.   Sports booking is hourly.

12.   Gym-style listings can operate on capacity rather than individual resources.

13.   Golf remains simplified in the prototype.

14.   Membership applications require document submission.

15.   Physical documents are verified by Chief.

16.   Membership cannot be cancelled after subscription.

17.   Expired membership data remains permanently stored.

18.   Membership renewal does not require resubmission of original documents.

19.   Members receive a three-day renewal grace period.

20.   Members retain facility access during the grace period.

21.   Online payments use bank/payment gateway APIs.

22.   Offline payments can be recorded as cash by authorized operational users.

23.   Staff can create today's and future bookings.

24.   Staff cannot modify past events.

25.   Staff can only view/search active members.

26.   Staff listing permissions are editable by Chief.

27.   Operational records cannot be deleted.

28.   Historical transactions retain their original charged price.

29.   Every sensitive administrative action should have an audit trail.

30.   Staff attendance will eventually be sourced from biometric machines.

31.   Golf Range onsite payment remains cash-based.

32.   Golf bucket tracking is outside the prototype.

33.   User categories are fixed and are not converted within the same account.

34.   Member IDs are system-generated and permanent.

35.   The backend must enforce authorization independently of the frontend.

# 55. Architectural Priority

1\. Business Rules
         ↓
 2\. Data Integrity
         ↓
 3\. Security / Permissions
         ↓
 4\. User Experience
         ↓
 5\. Visual Design
         ↓
 6\. Convenience Features

The UI should never be allowed to contradict the underlying business rules.

# 56. Final System Model

SPORTS ORGANIZATION
           │
  ┌────────┴─────────┐
  │                  │
 CUSTOMER SIDE    ADMIN SIDE
  │                  │
  ├─ Bachelor       HEAD OF SPORTS
  ├─ Master              │
  └─ Outsider       ┌────┼────┐
        │            │    │    │
   Member/Non      Chief Chief Chief
        │            │    │    │
  ┌─────┴─────┐    Staff Staff Staff
  │           │
 Membership  Booking
  │           │
 Access      Payment
 Rules
  │
 Facility/Listing
  │
 Schedule
  │
 Availability
 
 ALL SYSTEM ACTIONS
         ↓
    AUDIT TRAIL