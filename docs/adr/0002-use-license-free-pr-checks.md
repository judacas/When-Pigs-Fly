# 0002. Use license-free checks on public pull requests

Public contributions should be checkable without an Editor entitlement. Hosted GitHub Actions runs the staged project validator on every qualifying PR, including docs-only changes, using a read-only token and no stored secrets. A maintainer runs reviewed commits through the pinned local Editor for compilation, Unity tests and builds when warranted.

GameCI activation requires a Unity entitlement and secrets. Unity Build Automation would need to be connected to a Unity DevOps organization with verified Editor availability and costs. The [Unity guide](../unity.md) documents the evaluation and current verification split.
