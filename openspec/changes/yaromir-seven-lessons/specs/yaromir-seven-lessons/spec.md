## ADDED Requirements
### Requirement: Seven distinct lessons
The engine SHALL grant the seven spells defined in proposal.md once each per cast.
#### Scenario: Cast at any health
- **WHEN** KNZ-060 resolves
- **THEN** one uniformly selected lesson costs zero in hand and the other six cost one in the shuffled deck, with no immediate attack gain.
#### Scenario: Save and resume
- **WHEN** a match resumes
- **THEN** card costs, order, immunity and attack bonuses persist with their original durations.
#### Scenario: Turn ends
- **WHEN** the caster ends the turn
- **THEN** immunity and temporary attack expire while permanent attack remains even without a weapon.
